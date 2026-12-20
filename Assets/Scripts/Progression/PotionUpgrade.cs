// 포션 획득으로 늘어난 포션 수 (세이브의 additionPotionCount).
// 캐릭터에 채우는 일은 PlayerPool.RefillPotions 가 맡는다 (Changed 를 듣는다).

using System;

public interface IPotionUpgrade
{
    int Bonus { get; }
    event Action Changed;
    void Add();
}

public class PotionUpgrade : IPotionUpgrade, ISaveParticipant
{
    private int bonus;

    public int Bonus => bonus;
    public event Action Changed;

    public void Add()
    {
        bonus++;
        Changed?.Invoke();
    }

    public void OnNewGame(SaveData save)
    {
        bonus = 0;
        save.additionPotionCount = 0;
        Changed?.Invoke();
    }

    public void OnLoaded(SaveData save)
    {
        bonus = save.additionPotionCount;
        Changed?.Invoke();
    }

    public void OnSaving(SaveData save)
    {
        save.additionPotionCount = bonus;
    }
}
