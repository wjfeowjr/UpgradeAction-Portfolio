// 몬스터 한 종류의 고정 데이터 (Monster.json 한 줄을 해석한 것)
// 같은 종류의 몬스터는 하나를 같이 쓴다 (매번 문자열을 다시 자르지 않도록 MonsterProfiles 가 캐시한다).

using System.Collections.Generic;
using UnityEngine;

// 실제 이동 관련
public enum EAgroState
{
    Normal,  // 순찰
    Agro,    // 추적
    Return,  // 시작 위치로 복귀 (호버링 몬스터)
}

public enum EMonsterType
{
    Normal,
    MiniBoss,
    Boss,
    HiddenBoss,
}

public class MonsterPage
{
    public int hpPercent;               // 체력이 이 % 이하가 되면 이 페이지
    public IReadOnlyList<int> patterns; // 이 페이지에서 쓰는 패턴 번호
}

public class MonsterProfile
{
    private const char ListSeparator = ';';
    private const char GroupSeparator = 'ㅗ';

    public string Id { get; private set; }
    public int NameTalk { get; private set; }
    public BasicStat BaseStat { get; private set; }
    public int Gold { get; private set; }

    public bool StandMotion { get; private set; }
    public float AppearDelay { get; private set; }
    public float FirstCoolTime { get; private set; }
    public float GlobalCoolTime { get; private set; }

    public IReadOnlyList<Vector2> AttackRanges { get; private set; } // 패턴별 반경 (x, y)
    public IReadOnlyList<float> CoolTimes { get; private set; }      // 패턴별
    public IReadOnlyList<int> Priorities { get; private set; }       // 패턴별 (-1 이면 사용 안 함)
    public IReadOnlyList<MonsterPage> Pages { get; private set; }
    public int PatternCount => CoolTimes.Count;

    public Vector2 AgroRange { get; private set; }
    public Vector2 JumpRange { get; private set; }
    public Vector2 DropRange { get; private set; }
    public float TraceLength { get; private set; }   // 0 이면 플레이어를 돌아보지 않는다

    public bool Hovering { get; private set; }
    public IReadOnlyList<float> HoveringHeights { get; private set; }
    public float HoveringSpeed { get; private set; }
    public float CustomPatrol { get; private set; }  // 호버링 몬스터의 순찰 반경

    public IReadOnlyList<float> AppearShake { get; private set; }
    public string AppearEffect { get; private set; }
    public string DyingMiniEffect { get; private set; }
    public string DyingEffect { get; private set; }

    public static MonsterProfile From(MonsterData data)
    {
        string context = $"Monster.json {data.id}";
        var profile = new MonsterProfile
        {
            Id = data.id,
            NameTalk = data.talk,
            Gold = data.gold,
            BaseStat = new BasicStat
            {
                id = data.id,
                bodyType = TableParse.Enum<EBodyType>(data.bodyType, EBodyType.Normal, context),
                hp = data.hp,
                maxHp = data.hp,
                power = data.power,
                defence = data.defence,
                moveSpeed = data.moveSpeed,
                attackSpeed = data.attackSpeed,
                criticalChance = data.criticalChance,
                criticalDamage = data.criticalDamage,
                weight = data.weight,
                stagger = data.stagger,
                maxStagger = data.stagger,
                staggerTime = data.staggerTime,
            },

            StandMotion = data.standMotion,
            AppearDelay = data.appearDelay,
            FirstCoolTime = data.firstCoolTime,
            GlobalCoolTime = data.globalCoolTime,

            AttackRanges = ParseVectors(data.attackRange, context),
            CoolTimes = ParseFloats(data.coolTime, context),
            Priorities = ParseInts(data.priority, context),
            Pages = ParsePages(data.pageHp, data.pagePattern, context),

            AgroRange = TableParse.Vector2(data.agroRange, ListSeparator, context),
            JumpRange = TableParse.Vector2(data.jumpRange, ListSeparator, context),
            DropRange = TableParse.Vector2(data.dropRange, ListSeparator, context),
            TraceLength = data.traceLength,

            Hovering = data.hovering,
            HoveringHeights = ParseFloats(data.hoveringHeight, context),
            HoveringSpeed = data.hoveringSpeed,
            CustomPatrol = data.customPatrol,

            AppearShake = ParseFloats(data.appearShake, context),
            AppearEffect = Clean(data.appearEffect),
            DyingMiniEffect = Clean(data.dyingMiniEffect),
            DyingEffect = Clean(data.dyingEffect),
        };

        if (profile.AttackRanges.Count != profile.PatternCount || profile.Priorities.Count != profile.PatternCount)
            Debug.LogWarning($"[MonsterProfile] {data.id}: attackRange · coolTime · priority 의 패턴 수가 다릅니다.");

        return profile;
    }

    // 'None' 이나 빈 칸은 없는 것으로 본다
    private static string Clean(string id)
    {
        return string.IsNullOrWhiteSpace(id) || id.Trim() == "None" ? null : id.Trim();
    }

    private static List<float> ParseFloats(string text, string context)
    {
        var list = new List<float>();
        foreach (string part in (text ?? string.Empty).Split(ListSeparator))
            list.Add(TableParse.Float(part, 0f, context));
        return list;
    }

    private static List<int> ParseInts(string text, string context)
    {
        var list = new List<int>();
        foreach (string part in (text ?? string.Empty).Split(ListSeparator))
            list.Add(TableParse.Int(part, 0, context));
        return list;
    }

    private static List<Vector2> ParseVectors(string text, string context)
    {
        var list = new List<Vector2>();
        foreach (string group in (text ?? string.Empty).Split(GroupSeparator))
            list.Add(TableParse.Vector2(group, ListSeparator, context));
        return list;
    }

    private static List<MonsterPage> ParsePages(string pageHp, string pagePattern, string context)
    {
        var hps = ParseInts(pageHp, context);
        var groups = (pagePattern ?? string.Empty).Split(GroupSeparator);
        var pages = new List<MonsterPage>();
        for (int i = 0; i < groups.Length; i++)
        {
            pages.Add(new MonsterPage
            {
                hpPercent = i < hps.Count ? hps[i] : 0,
                patterns = ParseInts(groups[i], context),
            });
        }
        return pages;
    }
}

// 종류별 MonsterProfile 캐시
public class MonsterProfiles
{
    private readonly GameTables tables;
    private readonly Dictionary<string, MonsterProfile> cache = new Dictionary<string, MonsterProfile>();

    public MonsterProfiles(GameTables tables)
    {
        this.tables = tables;
    }

    // 없으면 null
    public MonsterProfile Get(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        if (cache.TryGetValue(id, out var profile))
            return profile;

        var data = tables.GetMonster(id);
        profile = data != null ? MonsterProfile.From(data) : null;
        cache[id] = profile;
        return profile;
    }
}
