// 팝업 공통: 열고 닫는 연출 (확대 · 축소, 페이드)과 시간 정지 요청
// 연출은 시간 정지 중에도 진행된다. 열림 연출이 끝나야(IsOpenComplete) 입력을 받는다.

using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

public abstract class PopupBase : MonoBehaviour
{
    private const float ScaleTime = 0.2f;

    [SerializeField] private GameObject uiObject;     // 확대 · 축소되는 본체
    [SerializeField] private CanvasGroup canvasGroup; // 페이드 대상

    protected ISoundPlayer sound;
    protected IMenuInput input;
    protected ILocalization localization;
    private IGameFlow flow;

    public bool IsOpenComplete { get; private set; }

    protected virtual void Awake()
    {
        sound = Services.Get<ISoundPlayer>();
        input = Services.Get<IMenuInput>();
        localization = Services.Get<ILocalization>();
        flow = Services.Get<IGameFlow>();
    }

    protected virtual void OnDisable()
    {
        // 연출 없이 꺼져도 이 팝업이 건 시간 정지는 거둔다
        flow.ResumeTime(this);
        IsOpenComplete = false;
    }

    protected async UniTask ExpansionOpen(bool timeStop)
    {
        Begin(timeStop);
        sound.Play(UISounds.PopupOpen);

        uiObject.transform.DOKill();
        uiObject.transform.localScale = Vector3.zero;
        uiObject.transform.DOScale(Vector3.one, ScaleTime).SetUpdate(true).SetLink(gameObject);
        await Opened(ScaleTime);
    }

    protected async UniTask ReductionClose()
    {
        IsOpenComplete = false;
        sound.Play(UISounds.Select);
        uiObject.transform.DOKill();
        uiObject.transform.DOScale(Vector3.zero, ScaleTime).SetUpdate(true).SetLink(gameObject);
        await Closed(ScaleTime);
    }

    protected async UniTask FadeOpen(float time, bool timeStop, bool playSound)
    {
        Begin(timeStop);
        if (playSound)
            sound.Play(UISounds.Fade);

        canvasGroup.DOKill();
        canvasGroup.alpha = 0f;
        canvasGroup.DOFade(1f, time).SetUpdate(true).SetLink(gameObject);
        await Opened(time);
    }

    protected async UniTask FadeClose(float time, bool playSound)
    {
        IsOpenComplete = false;
        if (playSound)
            sound.Play(UISounds.Fade);

        canvasGroup.DOKill();
        canvasGroup.DOFade(0f, time).SetUpdate(true).SetLink(gameObject);
        await Closed(time);
    }

    private void Begin(bool timeStop)
    {
        gameObject.SetActive(true);
        IsOpenComplete = false;
        if (timeStop)
            flow.StopTime(this);
    }

    private async UniTask Opened(float time)
    {
        if (await Wait.Unscaled(time, destroyCancellationToken))
            IsOpenComplete = true;
    }

    private async UniTask Closed(float time)
    {
        if (await Wait.Unscaled(time, destroyCancellationToken))
            gameObject.SetActive(false);
    }
}
