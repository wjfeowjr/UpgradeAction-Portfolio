// 몬스터 체력 표시: 일반 몬스터는 머리 위 체력바(TotalBar), 보스는 HUD 보스 체력(BossHealthChannel)
// 일반 · 보스 분기를 여기에 모은다. Monster 는 무슨 일이 있었는지만 알린다.

using UnityEngine;

public class MonsterHealthDisplay
{
    private const string HpBarId = "TotalBar";

    private readonly Character owner;
    private readonly Transform hpBarPos;          // 체력바가 따라갈 위치 (없으면 체력바 없음)
    private readonly IWorldUIPool uiPool;
    private readonly BossHealthChannel bossChannel;

    private TotalBar hpBar;
    private bool bossShown;

    public MonsterHealthDisplay(Character owner, Transform hpBarPos, IWorldUIPool uiPool, BossHealthChannel bossChannel)
    {
        this.owner = owner;
        this.hpBarPos = hpBarPos;
        this.uiPool = uiPool;
        this.bossChannel = bossChannel;
    }

    private bool IsBoss => owner.IsBoss;

    // 다시 생성될 때 (보스 체력은 다시 알려야 한다)
    public void ResetForSpawn() => bossShown = false;

    public bool BossShown => bossShown;

    // 일반 몬스터 머리 위 체력바를 띄운다 (이미 떠 있으면 그대로)
    public void ShowBar()
    {
        if (hpBar && hpBar.gameObject.activeSelf)
            return;

        if (!hpBarPos)
            return;

        // 체력바는 UI 라서 월드 UI 캔버스 안의 풀에서 꺼낸다
        var obj = uiPool.Spawn(HpBarId, hpBarPos.position);
        hpBar = obj ? obj.GetComponent<TotalBar>() : null;
        if (hpBar)
            hpBar.Bind(owner, hpBarPos);
    }

    // 보스 체력을 HUD 에 알린다 (한 번만)
    public void ShowBoss(string bossName)
    {
        if (bossShown)
            return;

        bossShown = true;
        bossChannel.RaiseAppeared(owner, bossName);
    }

    public void Hide()
    {
        if (hpBar)
            hpBar.gameObject.SetActive(false);
        hpBar = null;
    }

    public void OnDamaged()
    {
        if (IsBoss)
            bossChannel.RaiseDamaged(owner);
        else if (hpBar)
            hpBar.Reduce();
    }

    // 무력화 수치가 깎였다
    public void OnStaggerReduced()
    {
        if (IsBoss)
            bossChannel.RaiseStaggerChanged(owner);
        else if (hpBar)
            hpBar.ReduceStagger();
    }

    // 무력화 수치가 다시 찼다
    public void OnStaggerRestored()
    {
        if (IsBoss)
            bossChannel.RaiseStaggerChanged(owner);
        else if (hpBar)
            hpBar.RespawnStagger();
    }

    // 무력화됐다 (일반 몬스터 체력바의 무력화 게이지를 숨긴다)
    public void OnStaggered()
    {
        if (hpBar)
            hpBar.HideStagger();
    }
}
