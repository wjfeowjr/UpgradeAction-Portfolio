// 지원 언어 코드 (Talk.json 의 언어 열과 짝을 이룬다)
// 값은 Application.systemLanguage 의 이름과 같고 PlayerPrefs 에 그대로 저장되므로 바꾸지 않는다.

using System;
using UnityEngine;

public static class Languages
{
    public const string Korean = "Korean";
    public const string English = "English";
    public const string Japanese = "Japanese";
    public const string ChineseSimplified = "ChineseSimplified";
    public const string ChineseTraditional = "ChineseTraditional";
    public const string Spanish = "Spanish";
    public const string Russian = "Russian";
    public const string PortugueseBrazil = "PortugueseBrazil";

    // 설정 화면에서 고를 수 있는 언어 (러시아어 · 포르투갈어는 텍스트 길이 문제로 보류)
    public static readonly string[] Selectable =
    {
        Korean,
        English,
        Japanese,
        ChineseSimplified,
        ChineseTraditional,
        Spanish,
    };

    // 시스템 언어. 고를 수 없는 언어면 영어로 한다 (원본은 빈 글자가 나왔다).
    public static string SystemDefault => Normalize(Application.systemLanguage.ToString());

    public static string Normalize(string language)
    {
        return Array.IndexOf(Selectable, language) >= 0 ? language : English;
    }

    public static string Pick(TalkData talk, string language)
    {
        return language switch
        {
            Korean => talk.kr,
            English => talk.en,
            Japanese => talk.ja,
            ChineseSimplified => talk.cn,
            ChineseTraditional => talk.tw,
            Spanish => talk.es,
            Russian => talk.ru,
            PortugueseBrazil => talk.pt,
            _ => talk.en,
        };
    }
}

// 저장된 값이 지원하지 않는 언어면 영어로 바로잡는다
public class LanguageSetting : StringSetting
{
    public LanguageSetting(ISettingsStore store, string key) : base(store, key, Languages.SystemDefault) { }

    protected override string Sanitize(string raw) => Languages.Normalize(raw);
}
