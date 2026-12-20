// 인게임 HUD 묶음 (UI_Interface.prefab 의 루트)
// 각 화면(View)을 들고만 있다. 무엇을 언제 그릴지는 HudPresenter 가 정한다.

using System.Collections.Generic;
using UnityEngine;

public class UI_Interface : MonoBehaviour
{
    [SerializeField] private UIComboView comboView;
    [SerializeField] private UICharacterFaceView characterFaceView;
    [SerializeField] private UIHpView hpView;
    [SerializeField] private UIObjectInfoView objectInfoView;
    [SerializeField] private UIGoodsView goodsView;
    [SerializeField] private UIBossHpView bossHpView;
    [SerializeField] private UIPlaceNameView placeNameView;

    [Header("스킬")]
    [SerializeField] private RectTransform skillLayout;
    [SerializeField] private RectTransform waitingCharacterPos;
    [SerializeField] private WaitCharacterUI waitCharacter; // waitingCharacterPos 의 자식
    [SerializeField] private UISkillView changeSkillView;
    [SerializeField] private UISkillView potionSkillView;
    [SerializeField] private List<UISkillView> skillViews; // [0] 대시, [1~4] 스킬 1~4

    public UIComboView ComboView => comboView;
    public UICharacterFaceView CharacterFaceView => characterFaceView;
    public UIHpView HpView => hpView;
    public UIObjectInfoView ObjectInfoView => objectInfoView;
    public UIGoodsView GoodsView => goodsView;
    public UIBossHpView BossHpView => bossHpView;
    public UIPlaceNameView PlaceNameView => placeNameView;

    public UISkillView ChangeSkillView => changeSkillView;
    public UISkillView PotionSkillView => potionSkillView;
    public IReadOnlyList<UISkillView> SkillViews => skillViews;
    public WaitCharacterUI WaitCharacter => waitCharacter;

    // 스킬 설명창 위치 (스킬 칸 오른쪽 위)
    public Vector3 TooltipPos => new Vector2(skillLayout.position.x + 1.9f, skillLayout.position.y + 0.8f);

    // 대시 칸 바로 아래
    public Vector3 DashSkillPos => new Vector2(skillViews[0].transform.position.x, skillViews[0].transform.position.y - 0.1f);

    // 대기 중인 캐릭터 표시 위치
    public Vector3 WaitingCharacterPos => waitingCharacterPos.position;
}
