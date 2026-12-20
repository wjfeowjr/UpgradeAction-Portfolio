// 게이지 하나 (체력 · 실드 · 자원 · 무력화)
// mainGauge 는 현재 값, reduceGauge 는 줄어든 만큼 뒤늦게 따라오는 잔상이다.

using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Gauge : MonoBehaviour
{
    private const float ReduceDelay = 0.3f; // 잔상이 줄어들기 시작할 때까지

    [SerializeField] private Slider mainGauge;
    [SerializeField] private Slider reduceGauge;
    [SerializeField] private TextMeshProUGUI gaugeText;
    [SerializeField] private Image gaugeImage;

    private CancellationTokenSource gaugeAnimation;

    private void OnDisable()
    {
        CancelAnimation();
    }

    // "현재/최대"
    public void SetValueText(int current, int max)
    {
        if (gaugeText)
            gaugeText.SetText("{0}/{1}", current, max);
    }

    // "n%". 살아 있으면 최소 1%
    public void SetPercentText(int current, int max)
    {
        if (!gaugeText)
            return;

        float percent = max != 0 ? (float)current / max * 100 : 0;
        int display = percent is > 0 and < 1 ? 1 : (int)percent;
        gaugeText.SetText("{0}%", display);
    }

    // 잔상을 가득 채운다
    public void GaugeMax()
    {
        if (reduceGauge)
            reduceGauge.value = 1;
    }

    // 해당 비율로 즉시 고정 (잔상도 같이)
    public void GaugeSetting(float currentValue, float maxValue)
    {
        CancelAnimation();

        if (mainGauge && maxValue > 0)
            mainGauge.value = currentValue / maxValue;

        if (reduceGauge && mainGauge)
            reduceGauge.value = mainGauge.value;
    }

    // 0 에서부터 speed 로 차오른다
    public void GaugeFill(float currentValue, float maxValue, float speed)
    {
        if (!mainGauge || maxValue <= 0)
            return;

        if (reduceGauge)
            reduceGauge.value = 0;

        FillRoutine(currentValue / maxValue, speed, NewAnimation()).Forget();
    }

    // 현재 값은 바로 줄이고, 잔상은 잠시 뒤 speed 로 따라 줄어든다
    public void GaugeReduce(float currentValue, float maxValue, float speed)
    {
        if (!mainGauge || maxValue <= 0)
            return;

        mainGauge.value = currentValue / maxValue;
        if (currentValue <= 0)
            return;

        ReduceRoutine(speed, NewAnimation()).Forget();
    }

    public void SetGaugeSprite(Sprite sprite)
    {
        if (gaugeImage && sprite)
            gaugeImage.sprite = sprite;
    }

    private async UniTaskVoid FillRoutine(float target, float speed, CancellationToken ct)
    {
        while (mainGauge.value < target)
        {
            mainGauge.value += speed * Time.deltaTime;
            if (await UniTask.Yield(ct).SuppressCancellationThrow())
                return;
        }
        mainGauge.value = target;
    }

    private async UniTaskVoid ReduceRoutine(float speed, CancellationToken ct)
    {
        if (!reduceGauge)
            return;

        if (await UniTask.Delay(System.TimeSpan.FromSeconds(ReduceDelay), cancellationToken: ct).SuppressCancellationThrow())
            return;

        while (mainGauge.value < reduceGauge.value)
        {
            reduceGauge.value -= speed * Time.deltaTime;
            if (await UniTask.Yield(ct).SuppressCancellationThrow())
                return;
        }
        reduceGauge.value = mainGauge.value;
    }

    private CancellationToken NewAnimation()
    {
        CancelAnimation();
        gaugeAnimation = new CancellationTokenSource();
        return gaugeAnimation.Token;
    }

    private void CancelAnimation()
    {
        gaugeAnimation?.Cancel();
        gaugeAnimation?.Dispose();
        gaugeAnimation = null;
    }
}
