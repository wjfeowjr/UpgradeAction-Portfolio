// 보스 체력 · 무력화 게이지 (IBossHealthEvents → UIBossHpView)
// 무력화 게이지는 강한 아머 · 하이퍼 아머 보스에게만 보인다.
// 게이지를 새로 켜거나, 다른 보스로 바뀌거나, 가득 찼을 때(무력화 회복)만 즉시 고정한다.
// 그 밖의 변화(맞아서 줄어듦)는 잔상 연출로 보여 준다. 맞을 때마다 고정하면 잔상이 지워진다.

using System;

public class BossHpPresenter : IDisposable
{
    private readonly UIBossHpView view;
    private readonly IBossHealthEvents events;

    private Character staggerTarget; // 무력화 게이지가 지금 보여 주는 보스

    public BossHpPresenter(UIBossHpView view, IBossHealthEvents events)
    {
        this.view = view;
        this.events = events;

        view.HideHp();
        events.Appeared += OnAppeared;
        events.Damaged += OnDamaged;
        events.StaggerChanged += OnStaggerChanged;
        events.Hidden += OnHidden;
    }

    public void Dispose()
    {
        events.Appeared -= OnAppeared;
        events.Damaged -= OnDamaged;
        events.StaggerChanged -= OnStaggerChanged;
        events.Hidden -= OnHidden;
    }

    private void OnAppeared(Character boss, string bossName)
    {
        var stat = boss.Stats.Current;
        if (stat.hp <= 0)
            return;

        view.Show(bossName, stat.hp, stat.maxHp);
        OnStaggerChanged(boss);
    }

    private void OnDamaged(Character boss)
    {
        var stat = boss.Stats.Current;
        view.HpReduce(stat.hp, stat.maxHp);
        if (stat.hp <= 0)
            OnHidden();
    }

    private void OnStaggerChanged(Character boss)
    {
        if (!HasStaggerGauge(boss))
            return;

        var stat = boss.Stats.Current;
        if (stat.stagger <= 0)
        {
            view.HideStagger();
            return;
        }

        bool full = stat.stagger >= stat.maxStagger;
        if (!view.StaggerVisible || staggerTarget != boss || full)
        {
            view.SetStagger(stat.stagger, stat.maxStagger);
            staggerTarget = boss;
        }
        else
        {
            view.StaggerReduce(stat.stagger, stat.maxStagger);
        }
    }

    private void OnHidden()
    {
        view.HideHp();
        staggerTarget = null;
    }

    private static bool HasStaggerGauge(Character boss)
    {
        return boss.Stats.Current.bodyType is EBodyType.StrongArmor or EBodyType.HyperArmor;
    }
}
