// 획득 알림: 아이콘과 이름이 잠시 나타났다가 사라진다
// 아이템 · 유물 시스템을 만들면 그쪽에서 Show 를 부른다.

using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIObjectInfoView : MonoBehaviour
{
    private const float FadeDuration = 0.5f;
    private const float StayDuration = 1.5f;
    private const string ShowSound = "Upgrade";

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image image;
    [SerializeField] private TMP_Text objectText;

    private Sequence sequence;
    private ISoundPlayer sound;

    public void Init(ISoundPlayer soundPlayer)
    {
        sound = soundPlayer;
    }

    public void Show(Sprite icon, string objectName, int count)
    {
        sequence?.Kill();

        gameObject.SetActive(true);
        if (icon)
            image.sprite = icon;

        objectText.text = count <= 1 ? objectName : $"{objectName} x {count}";
        canvasGroup.alpha = 0f;

        sequence = DOTween.Sequence()
            .Append(canvasGroup.DOFade(1f, FadeDuration))
            .AppendInterval(StayDuration)
            .Append(canvasGroup.DOFade(0f, FadeDuration));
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
