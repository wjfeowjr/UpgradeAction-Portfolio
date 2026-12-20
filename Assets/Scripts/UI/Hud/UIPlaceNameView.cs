// 지역명 알림: 잠시 나타났다가 사라진다
// 지역 · 스테이지 시스템을 만들면 그쪽에서 Show 를 부른다.

using DG.Tweening;
using TMPro;
using UnityEngine;

public class UIPlaceNameView : MonoBehaviour
{
    private const float FadeDuration = 0.5f;
    private const float StayDuration = 1.5f;
    private const string ShowSound = "Upgrade";

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text placeText;

    private Sequence sequence;
    private ISoundPlayer sound;

    public void Init(ISoundPlayer soundPlayer)
    {
        sound = soundPlayer;
    }

    public void Show(string placeName)
    {
        sequence?.Kill();

        gameObject.SetActive(true);
        placeText.text = placeName;
        canvasGroup.alpha = 0f;

        sequence = DOTween.Sequence()
            .Append(canvasGroup.DOFade(1f, FadeDuration))
            .AppendInterval(StayDuration)
            .Append(canvasGroup.DOFade(0f, FadeDuration))
            .SetUpdate(true);
        sound?.Play(ShowSound);
    }

    public void HideImmediate()
    {
        sequence?.Kill();
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        sequence?.Kill();
    }
}
