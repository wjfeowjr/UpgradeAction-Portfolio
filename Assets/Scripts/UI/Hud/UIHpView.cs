// 플레이어 체력 · 실드 · 자원 게이지
// 실드는 체력 게이지 뒤에서 (체력 + 실드) 까지 채워, 체력 오른쪽 구간만 보이게 한다.
// 체력 + 실드가 최대 체력을 넘을 때만 게이지 전체 길이가 늘어난다.
// 값만 받아 그린다. 어떤 캐릭터인지는 모른다.

using UnityEngine;

public class UIHpView : MonoBehaviour
{
    private const float ReduceSpeed = 1.5f;

    [SerializeField] private Gauge hpGauge;
    [SerializeField] private Gauge shieldGauge;
    [SerializeField] private Gauge resourceGauge;

    // 즉시 고정
    public void SetHp(int hp, int shield, int maxHp)
    {
        float total = TotalLength(hp, shield, maxHp);

        shieldGauge.GaugeSetting(hp + shield, total);
        hpGauge.GaugeSetting(hp, total);
        hpGauge.SetValueText(hp, maxHp);
    }

    // 맞았을 때: 줄어든 만큼 잔상이 따라온다
    public void HpReduce(int hp, int shield, int maxHp)
    {
        float total = TotalLength(hp, shield, maxHp);

        shieldGauge.GaugeSetting(hp + shield, total);
        if (total > maxHp)
            hpGauge.GaugeSetting(hp, total);
        else
            hpGauge.GaugeReduce(hp, total, ReduceSpeed);

        hpGauge.SetValueText(hp, maxHp);
    }

    // gaugeSprite 가 null 이면 이미지는 그대로 둔다
    public void SetResource(int resource, int maxResource, Sprite gaugeSprite)
    {
        resourceGauge.GaugeSetting(resource, maxResource);
        resourceGauge.SetValueText(resource, maxResource);
        resourceGauge.SetGaugeSprite(gaugeSprite);
    }

    private static float TotalLength(int hp, int shield, int maxHp) => Mathf.Max(maxHp, hp + shield);
}
