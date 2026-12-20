// 보유 골드
// 몬스터를 처치하면 그 몬스터의 골드를 얻고(IMonsterEvents.Died), 상점에서 쓴다.
// 바뀔 때마다 GoldChannel 로 HUD 에 알린다.
// 세이브의 wallet 섹션을 읽고 쓴다 (ISaveParticipant). 슬롯 선택 화면용 요약(profile.gold)도 채운다.

using System;
using UnityEngine;

[Serializable]
public class WalletSaveData
{
    public int gold;
}

public interface IWallet
{
    int Gold { get; }

    void Add(int amount);

    // 모자라면 쓰지 않고 false
    bool TrySpend(int amount);
}

public class Wallet : IWallet, ISaveParticipant, IDisposable
{
    private readonly GoldChannel channel;
    private readonly IMonsterEvents monsters;
    private WalletSaveData data = new WalletSaveData();

    public int Gold => data.gold;

    public Wallet(GoldChannel channel, IMonsterEvents monsters)
    {
        this.channel = channel;
        this.monsters = monsters;
        monsters.Died += OnMonsterDied;
    }

    public void Dispose()
    {
        monsters.Died -= OnMonsterDied;
    }

    public void Add(int amount)
    {
        if (amount <= 0)
            return;

        data.gold += amount;
        Notify();
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0 || data.gold < amount)
            return false;

        data.gold -= amount;
        Notify();
        return true;
    }

    private void OnMonsterDied(Monster monster, int gold, Vector2 position) => Add(gold);

    private void Notify() => channel.RaiseGoldChanged(data.gold);

    #region 세이브

    public void OnNewGame(SaveData save)
    {
        data = new WalletSaveData();
        save.wallet = data;
        Notify();
    }

    public void OnLoaded(SaveData save)
    {
        data = save.wallet ?? new WalletSaveData();
        Notify();
    }

    public void OnSaving(SaveData save)
    {
        save.wallet = data;
        save.profile.gold = data.gold;
    }

    #endregion
}
