// 일반 몬스터 머리 위 체력바 (처음 맞을 때 나타난다)
// 체력은 "현재/최대" 와 잔상 게이지로, 무력화 게이지는 강한 아머 · 하이퍼 아머 몬스터만 보인다.
// 월드 UI 캔버스(WorldUICanvas)의 풀에서 꺼내 쓰고, 몬스터의 hpBarPos 를 따라다닌다.

using DG.Tweening;
using UnityEngine;

public class TotalBar : MonoBehaviour
{
    private const float ReduceSpeed = 1.5f;
    private const float StaggerRespawnTime = 0.5f;

    [SerializeField] private Gauge hpBar;
    [SerializeField] private Gauge staggerBar;

    private Character target;
    private Transform anchor;

    private void OnEnable()
    {
        if (hpBar)
            hpBar.GaugeMax();
        if (staggerBar)
            staggerBar.GaugeMax();
    }

    private void OnDisable()
    {
        target = null;
        anchor = null;
        if (staggerBar)
            staggerBar.transform.DOKill();
    }

    // 캐릭터가 물리 이동을 마친 뒤 따라가야 떨리지 않는다
    private void LateUpdate()
    {
        if (anchor)
            transform.position = anchor.position;
    }

    public void Bind(Character character, Transform followAnchor)
    {
        target = character;
        anchor = followAnchor;
        if (anchor)
            transform.position = anchor.position;
        var stat = character.Stats.Current;

        if (hpBar)
        {
            hpBar.GaugeSetting(stat.hp, stat.maxHp);
            hpBar.SetValueText(stat.hp, stat.maxHp);
        }

        if (staggerBar)
        {
            staggerBar.GaugeSetting(stat.stagger, stat.maxStagger);
            staggerBar.gameObject.SetActive(HasStaggerGauge(character));
        }
    }

    public void Reduce()
    {
        if (!target || !hpBar)
            return;

        var stat = target.Stats.Current;
        hpBar.SetValueText(stat.hp, stat.maxHp);
        hpBar.GaugeReduce(stat.hp, stat.maxHp, ReduceSpeed);
    }

    public void ReduceStagger()
    {
        if (!target || !staggerBar || !staggerBar.gameObject.activeSelf || target.ImmuneStagger)
            return;

        var stat = target.Stats.Current;
        if (stat.stagger > 0)
            staggerBar.GaugeReduce(stat.stagger, stat.maxStagger, ReduceSpeed);
    }

    public void HideStagger()
    {
        if (staggerBar)
            staggerBar.gameObject.SetActive(false);
    }

    // 무력화에서 회복하면 다시 차오르며 나타난다
    public void RespawnStagger()
    {
        if (!staggerBar || !target || !HasStaggerGauge(target))
            return;

        staggerBar.GaugeMax();
        staggerBar.gameObject.SetActive(true);
        staggerBar.transform.localScale = new Vector3(0, 1, 1);
        staggerBar.transform.DOScale(Vector3.one, StaggerRespawnTime);
    }

    private static bool HasStaggerGauge(Character character)
    {
        return character.Stats.Origin.bodyType is EBodyType.StrongArmor or EBodyType.HyperArmor;
    }
}
