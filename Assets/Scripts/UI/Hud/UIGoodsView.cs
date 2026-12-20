// 보유 골드
// 지갑(Wallet)의 골드가 바뀌면 NoticePresenter 가 SetGold 를 부른다.

using TMPro;
using UnityEngine;

public class UIGoodsView : MonoBehaviour
{
    [SerializeField] private TMP_Text goldText;

    // 천 단위 쉼표
    public void SetGold(int totalGold)
    {
        goldText.text = totalGold.ToString("N0");
    }
}
