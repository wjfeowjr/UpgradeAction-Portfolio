// 교체 대기 표시: 교체를 눌렀지만 바로 바꿀 수 없을 때(공격 · 스킬 중 등) 다음 캐릭터의 얼굴을 띄운다
// 언제 켜고 끌지는 WaitCharacterPresenter 가 정한다.

using UnityEngine;
using UnityEngine.UI;

public class WaitCharacterUI : MonoBehaviour
{
    [SerializeField] private Image characterImage;

    public void Show(Sprite face)
    {
        if (characterImage && face)
            characterImage.sprite = face;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
