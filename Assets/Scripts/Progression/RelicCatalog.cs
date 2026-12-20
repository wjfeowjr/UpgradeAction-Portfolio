// 유물 정적 데이터 (Relic.json 의 능력치 + Item.json 의 이름 · 설명)

using System;
using System.Collections.Generic;

public enum ERelicStat
{
    Power,
    Defence,
    MoveSpeed,       // %
    AttackSpeed,     // %
    CriticalPercent, // %p
    CriticalDamage,  // %p
    StaggerDamage,   // %p
}

public readonly struct RelicStat
{
    public ERelicStat Stat { get; }
    public int Value { get; }

    public RelicStat(ERelicStat stat, int value)
    {
        Stat = stat;
        Value = value;
    }
}

public class RelicInfo
{
    public string Id { get; }
    public int NameTalk { get; }
    public int ExplainTalk { get; }
    public IReadOnlyList<RelicStat> Stats { get; }

    public RelicInfo(RelicData relic, ItemData item)
    {
        Id = relic.id;
        NameTalk = item?.name ?? 0;
        ExplainTalk = item?.explain ?? 0;

        var stats = new List<RelicStat>();
        if (!string.IsNullOrWhiteSpace(relic.stat))
        {
            var names = relic.stat.Split(';');
            var values = (relic.value ?? string.Empty).Split(';');
            for (int i = 0; i < names.Length; i++)
            {
                int value = i < values.Length ? TableParse.Int(values[i], 0, relic.id) : 0;
                stats.Add(new RelicStat(TableParse.Enum<ERelicStat>(names[i], default, relic.id), value));
            }
        }
        Stats = stats;
    }
}

public class RelicCatalog
{
    private readonly Dictionary<string, RelicInfo> byId = new Dictionary<string, RelicInfo>();

    public RelicCatalog(GameTables tables)
    {
        foreach (var relic in tables.Relics)
        {
            if (string.IsNullOrEmpty(relic.id) || byId.ContainsKey(relic.id))
                continue;

            var item = tables.GetItem(relic.id);
            if (item == null)
                UnityEngine.Debug.LogWarning($"[RelicCatalog] Item.json 에 유물 {relic.id} 가 없습니다.");
            byId.Add(relic.id, new RelicInfo(relic, item));
        }
    }

    public RelicInfo Get(string id) => id != null && byId.TryGetValue(id, out var info) ? info : null;

    // 퍼센트로 표시하는 능력치인가
    public static bool IsPercent(ERelicStat stat) => stat is not (ERelicStat.Power or ERelicStat.Defence);

    private const int TalkStatNameStart = 50101; // ERelicStat 순서

    // "공격력 +4", "이동속도 +10%" (원본은 음수일 때 "--3" 처럼 나왔다)
    public static string StatText(RelicStat stat, ILocalization localization)
    {
        string sign = stat.Value >= 0 ? "+" : "-";
        string unit = IsPercent(stat.Stat) ? "%" : string.Empty;
        return $"{localization.GetTalk(TalkStatNameStart + (int)stat.Stat)} {sign}{Math.Abs(stat.Value)}{unit}";
    }

    // 능력치를 더한다 (속도는 기본 수치의 %, 나머지는 그대로)
    public static void AddTo(RelicStat relicStat, BonusStat equip, BasicStat origin)
    {
        int value = relicStat.Value;
        switch (relicStat.Stat)
        {
            case ERelicStat.Power:
                equip.power += value;
                break;
            case ERelicStat.Defence:
                equip.defence += value;
                break;
            case ERelicStat.MoveSpeed:
                equip.moveSpeed += origin.moveSpeed * (value * 0.01f);
                break;
            case ERelicStat.AttackSpeed:
                equip.attackSpeed += origin.attackSpeed * (value * 0.01f);
                break;
            case ERelicStat.CriticalPercent:
                equip.criticalChance += value;
                break;
            case ERelicStat.CriticalDamage:
                equip.criticalDamage += value;
                break;
            case ERelicStat.StaggerDamage:
                equip.staggerDamage += value;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(relicStat), relicStat.Stat, null);
        }
    }
}
