// 화면 전체 페이드
// PopupCanvas 의 가장 위 캔버스에 있는 검은 이미지 하나를 투명도로 조절한다.
// 시간 정지 중에도 동작한다. 다 밝아지면 이미지를 꺼서 입력 · 그리기를 막지 않는다.

using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public interface IScreenFader
{
    // 투명도 from → to. 0 이 밝음, 1 이 검정. 끝까지 진행했으면 true, 취소됐으면 false.
    UniTask<bool> FadeAsync(float from, float to, float duration, CancellationToken ct = default);
}

[RequireComponent(typeof(Image))]
public class ScreenFader : MonoBehaviour, IScreenFader
{
    private Image image;
    private int fadeVersion;

    private void Awake()
    {
        image = GetComponent<Image>();
        image.raycastTarget = true;
        SetAlpha(0f);
    }

    public async UniTask<bool> FadeAsync(float from, float to, float duration, CancellationToken ct = default)
    {
        // 앞의 페이드가 진행 중이면 이어받는다 (앞의 것은 끝나도 값을 덮어쓰지 않는다)
        int version = ++fadeVersion;
        image.DOKill();
        SetAlpha(from);
        image.enabled = true;

        var tween = image.DOFade(to, duration).SetUpdate(true).SetLink(gameObject);
        if (!await Wait.Unscaled(duration, ct))
        {
            tween.Kill();
            return false;
        }

        if (version != fadeVersion)
            return false;

        SetAlpha(to);
        return true;
    }

    private void SetAlpha(float alpha)
    {
        var color = image.color;
        color.a = alpha;
        image.color = color;
        image.enabled = alpha > 0f;
    }
}
