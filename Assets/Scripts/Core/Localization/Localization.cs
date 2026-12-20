// 다국어 문장 조회 (Talk.json)
// 언어는 GameplayOptions.Language 설정이 가진다. 설정이 바뀌면 LanguageChanged 로 화면들이 글자를 다시 쓴다.

using System;
using UnityEngine;

public interface ILocalization
{
    string Language { get; }
    event Action LanguageChanged;

    // 없는 idx 면 빈 문자열
    string GetTalk(int idx);

    // 이름 조회: 캐릭터 · 아이템 이름과 설명, 능력치 이름, 지역 이름
    string GetCharacterTalk(string id);
    string GetItemTalk(string id);
    string GetItemExplain(string id);
    string GetStatName(string statId);
    string GetPlaceName(ePlace place);
}

public class Localization : ILocalization, IDisposable
{
    private readonly GameTables tables;
    private readonly Setting<string> language;

    public string Language => language.Value;

    public event Action LanguageChanged;

    public Localization(GameTables tables, Setting<string> language)
    {
        this.tables = tables;
        this.language = language;
        language.Changed += OnLanguageChanged;
    }

    public void Dispose()
    {
        language.Changed -= OnLanguageChanged;
    }

    public string GetTalk(int idx)
    {
        var talk = tables.GetTalk(idx);
        if (talk == null)
        {
            Debug.LogWarning($"[Localization] Talk 테이블에 idx {idx} 가 없습니다.");
            return string.Empty;
        }

        return Languages.Pick(talk, Language) ?? string.Empty;
    }

    // ---- 이름 · 설명 조회 ----

    // 직업 이름
    public string GetCharacterTalk(string id)
    {
        return id switch
        {
            ConstValues.Berserker => GetTalk(50000),
            ConstValues.Gunner => GetTalk(50001),
            ConstValues.Fighter => GetTalk(50002),
            _ => default,
        };
    }

    // 아이템 이름 · 설명
    public string GetItemTalk(string id)
    {
        var item = tables.GetItem(id);
        return item != null ? GetTalk(item.name) : null;
    }

    public string GetItemExplain(string id)
    {
        var item = tables.GetItem(id);
        return item != null ? GetTalk(item.explain) : null;
    }

    // 스탯 이름
    public string GetStatName(string statId)
    {
        return statId switch
        {
            ConstValues.CritPercent => GetTalk(50105),
            _ => "Null!",
        };
    }

    // 지역 이름
    public string GetPlaceName(ePlace place)
    {
        int talk = PlaceTalk(place);
        return talk != 0 ? GetTalk(talk) : "Non";
    }

    // 지역 이름의 Talk idx (세이브 슬롯 요약에도 쓴다). 없는 지역이면 0
    public static int PlaceTalk(ePlace place)
    {
        return place switch
        {
            ePlace.Forest => 130000,
            ePlace.BaseCamp => 130001,
            ePlace.Dungeon => 130002,
            ePlace.Mine => 130003,
            ePlace.SnowField => 130004,
            _ => 0,
        };
    }

    private void OnLanguageChanged(string _)
    {
        LanguageChanged?.Invoke();
    }
}
