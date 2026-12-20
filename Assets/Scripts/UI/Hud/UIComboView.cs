// 콤보 표시: 맞힐 때마다 크게 튀었다가 줄어들고, 잠시 뒤 사라진다

using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class UIComboView : MonoBehaviour
{
    private const float ExpansionTime = 0.02f;
    private const float ReduceTime = 0.4f;
    private const float StayTime = 2.0f;
    private const float FadeTime = 0.1f;
    private const float PopScale = 2.0f;

    [SerializeField] private TMP_Text comboText;

    private CancellationTokenSource production;

    public void Hide()
    {
        Cancel();
        comboText.gameObject.SetActive(false);
    }

    public void Show(int comboCount)
    {
        Play(comboCount, NewProduction()).Forget();
    }

    private void OnDisable()
    {
        Hide();
    }

    private async UniTaskVoid Play(int comboCount, CancellationToken ct)
    {
        var text = comboText.transform;
        comboText.DOKill();
        text.DOKill();

        comboText.text = $"{comboCount} Combo!";
        comboText.color = Color.white;
        text.localScale = Vector3.one;
        comboText.gameObject.SetActive(true);

        text.DOScale(Vector3.one * PopScale, ExpansionTime).SetEase(Ease.Linear);
        if (!await Delay(ExpansionTime, ct))
            return;

        text.DOScale(Vector3.one, ReduceTime);
        if (!await Delay(ReduceTime + StayTime, ct))
            return;

        comboText.DOFade(0, FadeTime).SetEase(Ease.Linear);
        if (!await Delay(FadeTime, ct))
            return;

        comboText.gameObject.SetActive(false);
    }

    private static async UniTask<bool> Delay(float seconds, CancellationToken ct)
    {
        return !await UniTask.Delay(System.TimeSpan.FromSeconds(seconds), cancellationToken: ct).SuppressCancellationThrow();
    }

    private CancellationToken NewProduction()
    {
        Cancel();
        production = new CancellationTokenSource();
        return production.Token;
    }

    private void Cancel()
    {
        production?.Cancel();
        production?.Dispose();
        production = null;
    }
}
