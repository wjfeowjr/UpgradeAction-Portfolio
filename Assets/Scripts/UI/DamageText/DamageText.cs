// 데미지 · 회복 숫자 하나
// 커지며 떠올랐다가(up) → 원래 크기로 살짝 내려앉고(settle) → 천천히 내려가며 사라진다(fade).
// 다 사라지면 비활성화되어 DamageTextSpawner 가 다시 쓴다.

using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class DamageText : MonoBehaviour
{
    private const float SettleDrop = 0.1f;

    [SerializeField] private float arriveHeight = 0.7f;   // 떠오르는 높이 (월드)
    [SerializeField] private float upTime = 0.1f;
    [SerializeField] private float settleTime = 0.1f;
    [SerializeField] private float holdTime = 0f;          // 내려앉은 뒤 멈춰 있는 시간
    [SerializeField] private float fadeTime = 0.8f;
    [SerializeField] private float downTime = 3f;          // 시작 위치로 내려가는 시간 (fade 가 먼저 끝나면 그때 사라진다)
    [SerializeField] private Vector3 startScale = Vector3.one;
    [SerializeField] private Vector3 expansionScale = new(1.5f, 1.5f, 1.5f);

    private TextMeshProUGUI label;
    private Sequence sequence;

    // 사라질 때 스포너에게 돌려준다
    public event Action<DamageText> Released;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        label.raycastTarget = false;
    }

    private void OnDisable()
    {
        sequence?.Kill();
        sequence = null;
        Released?.Invoke(this);
    }

    // format 은 TMP SetText 형식 ("{0}", "{0}!", "+{0}") - 문자열을 새로 만들지 않는다
    public void Play(Vector3 position, int value, string format, Color color, float fontSize)
    {
        sequence?.Kill();

        transform.position = position;
        transform.localScale = startScale;
        transform.SetAsLastSibling(); // 새 숫자가 위에 그려진다

        label.fontSize = fontSize;
        label.SetText(format, value);
        color.a = 0f;
        label.color = color;

        float startY = position.y;
        float fadeEnd = upTime + settleTime + holdTime + fadeTime;

        sequence = DOTween.Sequence()
            .Append(transform.DOScale(expansionScale, upTime))
            .Join(label.DOFade(1f, upTime))
            .Join(transform.DOMoveY(startY + arriveHeight, upTime))
            .Append(transform.DOScale(startScale, settleTime))
            .Join(transform.DOMoveY(startY + arriveHeight - SettleDrop, settleTime))
            .AppendInterval(holdTime)
            .Append(label.DOFade(0f, fadeTime))
            .Join(transform.DOMoveY(startY, downTime))
            .InsertCallback(fadeEnd, () => gameObject.SetActive(false))
            .SetLink(gameObject);
    }
}
