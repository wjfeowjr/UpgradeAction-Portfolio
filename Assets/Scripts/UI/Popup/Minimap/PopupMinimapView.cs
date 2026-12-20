using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PopupMinimapView : MonoBehaviour
{
    private CancellationTokenSource minimapCancellation;
    
    [SerializeField] private TMP_Text checkText;
    [SerializeField] private TMP_Text cancelText;

    [SerializeField] private GameObject miniMapObject;
    [SerializeField] private GameObject miniMapLayout;
    [SerializeField] private GameObject[] arrowArray;

    public void SetMinimapText(string check, string cancel)
    {
        checkText.text = check;
        cancelText.text = cancel;
    }

    public void LimitAction(bool[] boolArray)
    {
        for (int i = 0; i < boolArray.Length; i++)
        {
            arrowArray[i].SetActive(!boolArray[i]);
        }
    }

    // 미니맵 콘텐츠 활성/비활성 (열기/닫기 페이드는 MinimapPopup 이 한다)
    public void SetMinimapActive(bool active)
    {
        miniMapObject.SetActive(active);
        miniMapLayout.SetActive(active);
    }
}
