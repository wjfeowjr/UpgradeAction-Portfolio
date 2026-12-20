// 경고 문구 띠 (포인트 부족, 잠긴 특성 등). 띠가 세로로 펼쳐졌다가 잠시 뒤 접히며 사라진다.

using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class WarningView : MonoBehaviour
{
    private const float ScaleTime = 0.3f;
    private static readonly Vector3 OpenScale = Vector3.one;
    private static readonly Vector3 ClosedScale = new Vector3(1f, 0f, 1f);

    [SerializeField] private TMP_Text messageText;
    [SerializeField] private GameObject warningLineObject;

    private CancellationTokenSource showing;

    // 이미 떠 있으면 새 문구로 처음부터 다시 보여 준다
    public async UniTask Show(string message, float holdTime)
    {
        showing?.Cancel();
        showing?.Dispose();
        showing = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        var ct = showing.Token;

        var line = warningLineObject.transform;
        messageText.text = message;
        line.DOKill();
        line.localScale = ClosedScale;
        line.DOScale(OpenScale, ScaleTime).SetEase(Ease.Linear).SetUpdate(true);
        if (!await Wait.Unscaled(holdTime, ct))
            return;

        line.DOScale(ClosedScale, ScaleTime).SetEase(Ease.Linear).SetUpdate(true);
        if (await Wait.Unscaled(ScaleTime, ct))
            gameObject.SetActive(false);
    }
}
