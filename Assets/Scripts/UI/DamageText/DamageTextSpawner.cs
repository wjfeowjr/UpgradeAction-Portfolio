// 데미지 · 회복 숫자를 띄운다 (IDamageTextSpawner 구현)
// 월드 UI 캔버스(WorldUICanvas) 하나에 숫자를 모아 그린다 (숫자마다 캔버스를 두지 않아 드로우콜이 늘지 않는다).
// 종류 · 맞은 쪽 진영별 색 · 크기 · 형식은 인스펙터에서 정한다.

using System;
using System.Collections.Generic;
using UnityEngine;

public class DamageTextSpawner : MonoBehaviour, IDamageTextSpawner
{
    [Serializable]
    private struct Style
    {
        public Color color;
        public float fontSize;
        [Tooltip("TMP SetText 형식. {0} 자리에 숫자가 들어간다")]
        public string format;

        public Style(Color color, float fontSize, string format = "{0}")
        {
            this.color = color;
            this.fontSize = fontSize;
            this.format = format;
        }
    }

    [SerializeField] private DamageText textPrefab;
    [SerializeField] private int prewarmCount = 20;

    [Header("적이 맞았을 때")]
    [SerializeField] private Style enemyNormal = new(Color.white, 55);
    [SerializeField] private Style enemyCritical = new(Color.yellow, 55, "{0}!");

    [Header("아군이 맞았을 때")]
    [SerializeField] private Style allyNormal = new(Color.red, 55);
    [SerializeField] private Style allyCritical = new(new Color(1f, 0.55f, 0f), 55, "{0}!");

    [Header("공통")]
    [SerializeField] private Style additional = new(Color.cyan, 35);
    [SerializeField] private Style dot = new(new Color(1f, 0.55f, 0f), 35);
    [SerializeField] private Style heal = new(Color.green, 35, "+{0}");

    private readonly Stack<DamageText> idle = new();

    private void Awake()
    {
        for (int i = 0; i < prewarmCount; i++)
            Create().gameObject.SetActive(false);
    }

    public void Show(Vector3 position, int value, EDamageText kind, Faction victim)
    {
        if (!textPrefab)
            return;

        // 같은 캔버스의 체력바 · 말풍선이 나중에 만들어져도 숫자가 위에 그려지게 한다
        transform.SetAsLastSibling();

        var style = StyleOf(kind, victim);
        var text = idle.Count > 0 ? idle.Pop() : Create();
        text.gameObject.SetActive(true);
        text.Play(position, value, style.format, style.color, style.fontSize);
    }

    private Style StyleOf(EDamageText kind, Faction victim)
    {
        bool ally = victim == Faction.Player;
        return kind switch
        {
            EDamageText.Critical => ally ? allyCritical : enemyCritical,
            EDamageText.Additional => additional,
            EDamageText.Dot => dot,
            EDamageText.Heal => heal,
            _ => ally ? allyNormal : enemyNormal,
        };
    }

    private DamageText Create()
    {
        var text = Instantiate(textPrefab, transform);
        text.Released += released => idle.Push(released);
        return text;
    }
}
