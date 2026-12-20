using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

public class PopupGuideView : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text explainText;
    [SerializeField] private TMP_Text closeText;
    [SerializeField] private Image[] guideImages;
    [SerializeField] private SpriteAtlas guideAtlas;

    private UISpriteSource sprites;

    public void SetModel(string guideTitle, string guideMessage, IReadOnlyList<string> imgNameList, string close)
    {
        titleText.text = guideTitle;
        explainText.text = guideMessage;
        closeText.text = close;
        
        for (int i = 0; i < guideImages.Length; i++)
        {
            if (i < imgNameList.Count)
            {
                guideImages[i].transform.parent.parent.gameObject.SetActive(true);
                guideImages[i].sprite = (sprites ??= new UISpriteSource(guideAtlas)).Get(imgNameList[i]);
            }
            else
            {
                guideImages[i].transform.parent.parent.gameObject.SetActive(false);
            }
        }
    }
}
