// 스킬 슬롯 하나: 아이콘, 키 이름, 쿨타임(원형 채움 + 숫자), 스택 수
// 일반형: 쿨타임이 도는 동안 남은 시간을 보여 준다.
// 스택형: 스택이 남아 있으면 기본 쿨타임을, 다 쓰면 스택 충전 시간을 보여 준다.
//         스택 충전 시간이 없는 것(포션)은 남은 개수만 보여 주고, 0 이면 사용 불가 표시.
// 값만 받아 그린다 (CooldownDisplay). 게임 쪽 쿨타임 타입은 모른다.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스킬 칸에 보여 줄 쿨타임 값 (매 프레임 만들어 넘기므로 struct)
public readonly struct CooldownDisplay
{
    public readonly float coolTime;      // 기본 쿨타임
    public readonly float current;       // 기본 쿨타임 경과
    public readonly bool isStack;
    public readonly float stackCoolTime; // 스택 하나 충전 시간 (0 이면 충전 없음)
    public readonly float stackCurrent;
    public readonly int stack;

    public CooldownDisplay(float coolTime, float current, bool isStack, float stackCoolTime, float stackCurrent, int stack)
    {
        this.coolTime = coolTime;
        this.current = current;
        this.isStack = isStack;
        this.stackCoolTime = stackCoolTime;
        this.stackCurrent = stackCurrent;
        this.stack = stack;
    }
}

public class UISkillView : MonoBehaviour
{
    [SerializeField] private Image skillImage;
    [SerializeField] private Image coolTimeImage;
    [SerializeField] private Image stackCoolTimeImage;

    [SerializeField] private TMP_Text skillKey;
    [SerializeField] private TMP_Text coolTimeText;
    [SerializeField] private TMP_Text stackText;

    [SerializeField] private GameObject coolTimeObject;
    [SerializeField] private GameObject cantSkillObject;

    // 매 프레임 불리므로 표시가 실제로 바뀔 때만 문자열을 만든다
    private const int NoCache = int.MinValue;
    private int cachedCoolTimeTenth = NoCache; // 쿨타임 × 10 (표시 단위)
    private int cachedStack = NoCache;
    private static readonly string[] StackNumbers = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

    public string SkillId { get; private set; }

    // 슬롯에 스킬을 넣는다. skillId 가 비어 있으면 빈 슬롯.
    // keepStackText: 스택 숫자 표시 여부를 여기서 정하지 않는다 (포션은 개수에 따라 UpdateCoolTime 이 정한다)
    public void SetSkill(string keyName, string skillId, Sprite icon, bool isStack, bool keepStackText = false)
    {
        SkillId = skillId;
        cachedCoolTimeTenth = NoCache;
        cachedStack = NoCache;

        skillKey.text = keyName;

        bool hasSkill = !string.IsNullOrEmpty(skillId);
        skillImage.gameObject.SetActive(hasSkill);
        coolTimeText.gameObject.SetActive(hasSkill);
        coolTimeObject.SetActive(hasSkill);

        if (!keepStackText)
            stackText.gameObject.SetActive(isStack);
        stackCoolTimeImage.gameObject.SetActive(isStack);

        if (hasSkill && icon)
            skillImage.sprite = icon;
    }

    public void UpdateCoolTime(in CooldownDisplay cooldown)
    {
        if (cooldown.isStack)
            UpdateStack(cooldown);
        else
            UpdateNormal(cooldown);
    }

    private void UpdateNormal(in CooldownDisplay cooldown)
    {
        float left = cooldown.coolTime - cooldown.current;
        SetActive(coolTimeText.gameObject, left > 0);
        SetActive(coolTimeObject, left > 0);
        SetCoolTimeText(left);
        coolTimeImage.fillAmount = Ratio(left, cooldown.coolTime);

        SetActive(stackText.gameObject, false);
        SetActive(stackCoolTimeImage.gameObject, false);
        SetActive(cantSkillObject, false);
    }

    private void UpdateStack(in CooldownDisplay cooldown)
    {
        int stack = cooldown.stack;

        // 충전 시간이 없는 스택 (포션): 남은 개수만
        if (cooldown.stackCoolTime <= 0)
        {
            SetActive(coolTimeImage.gameObject, false);
            SetActive(stackCoolTimeImage.gameObject, false);
            SetActive(coolTimeText.gameObject, false);
            SetActive(coolTimeObject, false);
            SetActive(stackText.gameObject, stack > 0);
            SetStackText(stack);
            SetActive(cantSkillObject, stack == 0);
            return;
        }

        float left = cooldown.coolTime - cooldown.current;
        float stackLeft = cooldown.stackCoolTime - cooldown.stackCurrent;

        // 스택이 남아 있으면 기본 쿨타임, 다 썼으면 스택 충전 시간을 보여 준다
        float shown = stack > 0 ? left : stackLeft;
        float shownMax = stack > 0 ? cooldown.coolTime : cooldown.stackCoolTime;
        SetActive(coolTimeText.gameObject, shown > 0);
        SetActive(coolTimeObject, shown > 0);
        SetCoolTimeText(shown);
        coolTimeImage.fillAmount = Ratio(shown, shownMax);

        // 기본 쿨타임이 도는 동안은 스택 충전이 보이지 않는다
        SetActive(stackText.gameObject, stack > 0);
        SetActive(stackCoolTimeImage.gameObject, left <= 0 && stack > 0);
        SetStackText(stack);
        stackCoolTimeImage.fillAmount = Ratio(stackLeft, cooldown.stackCoolTime);

        SetActive(cantSkillObject, false);
    }

    private void SetCoolTimeText(float value)
    {
        int tenth = Mathf.RoundToInt(value * 10f);
        if (tenth == cachedCoolTimeTenth)
            return;

        cachedCoolTimeTenth = tenth;
        coolTimeText.text = value.ToString("F1");
    }

    private void SetStackText(int stack)
    {
        if (stack == cachedStack)
            return;

        cachedStack = stack;
        stackText.text = stack >= 0 && stack < StackNumbers.Length ? StackNumbers[stack] : stack.ToString();
    }

    private static float Ratio(float value, float max) => max > 0 ? value / max : 0;

    private static void SetActive(GameObject target, bool active)
    {
        if (target.activeSelf != active)
            target.SetActive(active);
    }
}
