// 캐릭터 창 [스킬 / 특성] 페이지의 스킬 1~4 슬롯 표시 (HUD 의 SkillLayout 을 복사해 쓴다)
// 슬롯마다 장착된 스킬 아이콘과 키 이름을 보여 준다. 쿨타임은 그리지 않는다.
// 슬롯 고르기 중에는 고른 칸만 키우고 나머지는 흐리게 한다.

using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class SkillSlotLayout : MonoBehaviour
{
    private const float ScaleTime = 0.2f;
    private const float DimAlpha = 0.4f;

    [SerializeField] private UISkillView[] slotViews; // 스킬 1~4 (InputNames.SkillSlots 순서)
    [SerializeField] private float selectedScale = 1.15f;

    private CanvasGroup[] groups;
    private Tween[] tweens;

    public int Count => slotViews.Length;

    private void Awake()
    {
        groups = new CanvasGroup[slotViews.Length];
        tweens = new Tween[slotViews.Length];
        for (int i = 0; i < slotViews.Length; i++)
        {
            if (!slotViews[i].TryGetComponent(out groups[i]))
                groups[i] = slotViews[i].gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnDisable()
    {
        // 다음에 열 때 고르기 표시가 남지 않게 바로 되돌린다
        for (int i = 0; i < tweens.Length; i++)
        {
            tweens[i]?.Kill();
            tweens[i] = null;
            slotViews[i].transform.localScale = Vector3.one;
            if (groups[i])
                groups[i].alpha = 1f;
        }
    }

    // skillIds: 슬롯마다 장착된 스킬 id (빈 칸은 빈 문자열)
    public void SetSlots(IReadOnlyList<string> skillIds, Func<int, string> keyName, Func<string, Sprite> icon)
    {
        for (int i = 0; i < slotViews.Length; i++)
        {
            string skillId = i < skillIds.Count ? skillIds[i] : null;
            bool hasSkill = !string.IsNullOrEmpty(skillId);
            slotViews[i].SetSkill(keyName(i), skillId, hasSkill ? icon(skillId) : null, false);
            slotViews[i].UpdateCoolTime(new CooldownDisplay(0, 0, false, 0, 0, 0)); // 쿨타임 표시 끄기
        }
    }

    // index 가 범위 밖이면 고르기 표시를 모두 끈다
    public void Select(int index)
    {
        bool selecting = index >= 0 && index < slotViews.Length;
        for (int i = 0; i < slotViews.Length; i++)
        {
            bool selected = i == index;
            if (groups != null && groups[i])
                groups[i].alpha = !selecting || selected ? 1f : DimAlpha;
            ScaleTo(i, selected ? selectedScale : 1f);
        }
    }

    // 시간이 멈춘 팝업에서도 움직인다
    private void ScaleTo(int index, float scale)
    {
        if (tweens == null)
            return;

        tweens[index]?.Kill();
        tweens[index] = slotViews[index].transform.DOScale(scale, ScaleTime).SetEase(Ease.OutQuad).SetUpdate(true);
    }
}
