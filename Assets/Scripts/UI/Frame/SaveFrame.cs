// 세이브 슬롯 하나 (빈 슬롯이면 '새 게임', 있으면 장소 · 골드 · 파티 얼굴)

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveFrame : ExpansionUiObject
{
    [SerializeField] private GameObject newGameObject;
    [SerializeField] private GameObject saveGameObject;

    [SerializeField] private TMP_Text newGameText;
    [SerializeField] private TMP_Text placeText;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text numText;
    [SerializeField] private Image[] characterImages;

    public void SetEmpty(string slotName, string newGameName)
    {
        numText.text = slotName;
        newGameText.text = newGameName;
        newGameObject.SetActive(true);
        saveGameObject.SetActive(false);
    }

    public void SetSave(string slotName, string place, int gold, Sprite[] faces)
    {
        numText.text = slotName;
        placeText.text = place;
        goldText.text = gold == 0 ? "0" : gold.ToString("#,###");
        newGameObject.SetActive(false);
        saveGameObject.SetActive(true);

        for (int i = 0; i < characterImages.Length; i++)
        {
            bool hasFace = i < faces.Length && faces[i];
            characterImages[i].gameObject.SetActive(hasFace);
            if (hasFace)
                characterImages[i].sprite = faces[i];
        }
    }
}
