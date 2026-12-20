// 고를 수 있는 UI 항목. 선택되면 선택 표시를 켜고 살짝 커진다.

using DG.Tweening;
using UnityEngine;

public class ExpansionUiObject : TextUiObject
{
    private const float ScaleTime = 0.2f;

    [SerializeField] protected GameObject[] selectObjects;
    [SerializeField] protected GameObject[] unSelectObjects;

    private Tween scaleTween;

    public virtual void SelectObjectActive(bool active)
    {
        foreach (var selectObject in selectObjects)
            selectObject.SetActive(active);

        foreach (var unSelectObject in unSelectObjects)
            unSelectObject.SetActive(!active);
    }

    public void Expansion(float scale)
    {
        ScaleTo(scale);
    }

    public void Reduction()
    {
        ScaleTo(1f);
    }

    // 시간이 멈춘 팝업에서도 움직인다
    private void ScaleTo(float scale)
    {
        scaleTween?.Kill();
        scaleTween = transform.DOScale(scale, ScaleTime).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    protected virtual void OnDisable()
    {
        scaleTween?.Kill();
        scaleTween = null;
    }
}
