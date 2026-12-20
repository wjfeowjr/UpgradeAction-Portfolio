// 신난다 신나! (거너) - 자원이 쌓일수록 치명타 확률이 오르고, 일정 이상이면 버프를 유지한다.
// 피격하면 자원을 잃고 그만큼 되돌아간다.

public class SmileShotPassive : PlayerPassiveBase
{
    public const string PassiveId = "SmileShot";
    private const string CriticalStat = "CritPercent";

    public override string Id => PassiveId;

    public override void OnCharacterChanged(IPassiveHost host) => RefreshGain(host);

    public override void OnGainResource(IPassiveHost host) => RefreshGain(host);

    public override void OnAfterTakeDamage(IPassiveHost host)
    {
        var data = host.GetPassiveData(Id);

        host.Resource = System.Math.Max(0, host.Resource - data.penaltyValue);
        if (host.Resource < data.getBuffResource)
            host.RemoveBuff(data.buffId);

        RefreshCriticalChance(host, data);
    }

    private void RefreshGain(IPassiveHost host)
    {
        var data = host.GetPassiveData(Id);

        if (host.Resource >= data.getBuffResource)
            host.AddBuff(data.buffId, data.buffValue, data.buffTime, 0);

        RefreshCriticalChance(host, data);
    }

    // 자원 valueResource 마다 치명타 확률 resourceValue 증가
    private void RefreshCriticalChance(IPassiveHost host, PassiveData data)
    {
        if (data.resourceStat != CriticalStat)
            return;

        int cycle = data.valueResource > 0 ? host.Resource / data.valueResource : 0;
        host.SetPassiveCriticalChance(data.resourceValue * cycle);
        host.RecalculateStats();
    }
}
