using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PopupGameOverView : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private GameObject bgObject;
    [SerializeField] private GameObject[] playerObjects;

    public void SetModel(string title, string message)
    {
        titleText.text = title;
        messageText.text = message;
        
        for (int i = 0; i < playerObjects.Length; i++)
            playerObjects[i].SetActive(i < Services.Get<IPartyRoster>().Members.Count);
    }

    public void BgActive(bool active)
    {
        bgObject.SetActive(active);
    }
}
