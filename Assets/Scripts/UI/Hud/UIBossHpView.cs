// 보스 이름 · 체력 · 무력화 게이지
// 값만 받아 그린다. 무력화 게이지를 띄울지, 언제 즉시 고정할지는 BossHpPresenter 가 정한다.

using TMPro;
using UnityEngine;

public class UIBossHpView : MonoBehaviour
{
    private const float ReduceSpeed = 1.5f;

    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Gauge hpGauge;
    [SerializeField] private Gauge staggerGauge;

    public Transform StaggerGaugeTransform => staggerGauge.transform;

    public void Show(string bossName, int hp, int maxHp)
    {
        gameObject.SetActive(true);
        nameText.gameObject.SetActive(true);
        nameText.text = bossName;
        hpGauge.GaugeSetting(hp, maxHp);
        hpGauge.SetValueText(hp, maxHp);
    }

    public void HideHp()
    {
        HideStagger();
        gameObject.SetActive(false);
    }

    public void HpReduce(int hp, int maxHp)
    {
        hpGauge.GaugeReduce(hp, maxHp, ReduceSpeed);
        hpGauge.SetValueText(hp, maxHp);
    }

    // 무력화 게이지를 켜고 해당 비율로 즉시 고정
    public void SetStagger(int stagger, int maxStagger)
    {
        staggerGauge.gameObject.SetActive(true);
        staggerGauge.GaugeSetting(stagger, maxStagger);
        staggerGauge.SetValueText(stagger, maxStagger);
    }

    // 줄어든 만큼 잔상이 따라온다
    public void StaggerReduce(int stagger, int maxStagger)
    {
        staggerGauge.GaugeReduce(stagger, maxStagger, ReduceSpeed);
        staggerGauge.SetValueText(stagger, maxStagger);
    }

    public void HideStagger()
    {
        staggerGauge.gameObject.SetActive(false);
    }

    public bool StaggerVisible => staggerGauge.gameObject.activeSelf;
}
