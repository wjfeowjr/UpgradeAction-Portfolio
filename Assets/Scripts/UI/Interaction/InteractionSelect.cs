using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class InteractionSelect : MonoBehaviour
{
    [SerializeField] private TMP_Text selectKey;
    [SerializeField] private TMP_Text[] selectTexts;
    
    private Vector3 basicScale = Vector3.one;
    private Vector3 expansionScale = new Vector3(1.05f, 1.05f, 1.05f);
    private float delay = 0.2f;
    private float duration = 0.1f;

    private bool choiceReady;
    [SerializeField] private int currentIdx;
    private List<int> talkIdxList = new List<int>();
    private List<string> choiceIdList = new List<string>();

    private Tween[] expansionTween;
    private Action<string> dialogueAction;
    private Action<int> normalAction;
    private Action closeAction;
    private CancellationTokenSource waitCancellation;

    private void Awake()
    {
        selectKey.text = KeyInput.Name(InputNames.Submit);
    }

    private void OnEnable()
    {
        ChoiceDelay().Forget();
    }

    private void Update()
    {
        if(!choiceReady)
            return;
        
        if (KeyInput.Down(InputNames.MoveUp))
        {
            CurrentIdxMinus();
            SelectChoice(currentIdx);
            Services.Get<ISoundPlayer>().Play(ConstValues.Jump2);
        }
        if (KeyInput.Down(InputNames.MoveDown))
        {
            CurrentIdxPlus();
            SelectChoice(currentIdx);
            Services.Get<ISoundPlayer>().Play(ConstValues.Jump2);
        }
        
        if (KeyInput.Down(InputNames.Submit))
        {
            dialogueAction?.Invoke(choiceIdList[currentIdx]);
            normalAction?.Invoke(currentIdx);
        }
        
        if (KeyInput.Down(InputNames.Cancel))
        {
            closeAction.Invoke();
        }
    }

    private async UniTaskVoid ChoiceDelay()
    {
        choiceReady = false;
        
        waitCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        if (!await Wait.Seconds(delay, waitCancellation.Token))
            return;
        
        choiceReady = true;
    }

    private void CurrentIdxPlus()
    {
        currentIdx++;
        if (currentIdx > talkIdxList.Count - 1)
            currentIdx = 0;
    }
    private void CurrentIdxMinus()
    {
        currentIdx--;
        if (currentIdx < 0)
            currentIdx = talkIdxList.Count - 1;
    }

    public void SetDelay()
    {
        currentIdx = 0;
        SelectChoice(currentIdx);
    }

    public void SetAction(Action<string> interaction, Action close)
    {
        dialogueAction = interaction;
        closeAction = close;
    }
    public void SetAction(Action<int> interaction, Action close)
    {
        normalAction = interaction;
        closeAction = close;
    }
    
    public void StartSetting(List<int> selectList, List<string> idList)
    {
        currentIdx = 0;
        talkIdxList = selectList;
        choiceIdList = idList;
        expansionTween = new Tween[selectTexts.Length];

        foreach (var selectText in selectTexts)
        {
            selectText.color = ConstValues.WhiteColor;
            selectText.transform.localScale = Vector3.one;
            selectText.gameObject.SetActive(false);
        }

        for (int i = 0; i < talkIdxList.Count; i++)
        {
            selectTexts[i].text = Services.Get<ILocalization>().GetTalk(talkIdxList[i]);
            selectTexts[i].gameObject.SetActive(true);
        }

        SelectChoice(currentIdx);
    }

    public void RefreshTalk()
    {
        for (int i = 0; i < talkIdxList.Count; i++)
            selectTexts[i].text = Services.Get<ILocalization>().GetTalk(talkIdxList[i]);
    }

    private void SelectChoice(int idx)
    {
        for (int i = 0; i < expansionTween.Length; i++)
        {
            if (i == idx)
            {
                Expansion(i);
            }
            else
            {
                Reduce(i);
            }
        }
    }

    private void Expansion(int idx)
    {
        selectTexts[idx].color = ConstValues.YellowColor;
        if (selectTexts[idx].transform.localScale == expansionScale)
            return;
        
        if(expansionTween[idx] != null)
            expansionTween[idx].Kill();
        
        expansionTween[idx] = selectTexts[idx].transform.DOScale(expansionScale, duration).SetEase(Ease.Linear);
    }

    private void Reduce(int idx)
    {
        selectTexts[idx].color = ConstValues.WhiteColor;
        if (selectTexts[idx].transform.localScale == basicScale)
            return;
        
        if(expansionTween[idx] != null)
            expansionTween[idx].Kill();
        
        expansionTween[idx] = selectTexts[idx].transform.DOScale(basicScale, duration).SetEase(Ease.Linear);
    }
}
