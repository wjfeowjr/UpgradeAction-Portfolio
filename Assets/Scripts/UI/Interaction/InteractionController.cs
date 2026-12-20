using System;
using System.Collections.Generic;
using UnityEngine;

// 상호작용 프롬프트와 선택지를 담당하는 컴포넌트.
//
// 이전에는 Character 가 이 클래스를 상속했다.
// 그래서 몬스터 21 종과 플레이어 3 종이 쓰지도 않는 상호작용 API 15 개를 물려받았고,
// 이 파일을 고치면 캐릭터/몬스터/NPC/문/레버/보물상자가 전부 영향을 받았다.
//
// 지금은 실제로 필요한 쪽만 붙인다.
// - World/Object 계열(Elevator, Lever, LockDoor, SaveObject, PortalObject,
//   RoomObject, RoomTreasureBox)은 그대로 상속한다. Character 와 무관하다.
// - Npc 는 Character 를 이미 상속하므로 컴포넌트로 붙여 쓴다.
public class InteractionController : MonoBehaviour
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    [SerializeField] private Transform objectPos;
    [SerializeField] private Transform selectPos;
    
    private InteractionObject interactionObject;
    private InteractionSelect interactionSelect;

    protected bool isPlayerTouch;
    private int talkIdx;
    private string keyCode;

    public InteractionObject InteractionObject => interactionObject;

    public bool IsPlayerTouch
    {
        get => isPlayerTouch;
        set => isPlayerTouch = value;
    }

    public virtual void SpawnInteractionObject()
    {
        interactionObject.gameObject.SetActive(true);
        interactionObject.transform.position = objectPos.position;
        interactionObject.Expansion();
    }
    
    public void ReduceInteractionObject()
    {
        interactionObject.Reduce().Forget();
    }

    protected void ActiveInteractionObject(bool active)
    {
        interactionObject.gameObject.SetActive(active);
    }
    
    public void SetInteractionAction(Action action, int idx, string key)
    {
        talkIdx = idx;
        keyCode = key;
        if (!interactionObject)
        {
            interactionObject = SpawnInteraction(ConstValues.InteractionUI, objectPos).GetComponent<InteractionObject>();
            interactionObject.SetTalkText(talkIdx);
            interactionObject.SetKeyText(keyCode);
            interactionObject.SetInteractionAction(action);
            interactionObject.gameObject.SetActive(false);
        }
    }

    public virtual void RefreshTalkText()
    {
        if(interactionObject)
            interactionObject.SetTalkText(talkIdx);
        if (interactionSelect)
            interactionSelect.RefreshTalk();
    }

    public void RefreshKeyText(string key)
    {
        keyCode = key;
        if(interactionObject)
            interactionObject.SetKeyText(keyCode);
    }
    
    private GameObject SpawnInteraction(string id, Transform pos)
    {
        var obj = Services.Get<IWorldUIPool>().SpawnNew(id, pos.position);
        
        var uiData = Services.Get<GameTables>().GetSpawnedObject(id);
        if (uiData == null)
            return obj;
        
        var spawnedObject = obj.GetComponent<SpawnedObject>();
        if (!spawnedObject)
            spawnedObject = obj.AddComponent<SpawnedObject>();
        
        spawnedObject.Setup(uiData, transform.localScale.x);
        spawnedObject.Activate();
        
        if (spawnedObject.TracePos)
        {
            var trace = obj.GetComponent<Trace>();
            if(!trace)
                trace = obj.AddComponent<Trace>();
            
            trace.SetTarget(pos);
        }

        return obj;
    }
    
    // 최초 대화
    protected void FirstDialog(Action dialogueAction, Action closeAction)
    {
        
    }
    
    // 대화 선택지 및 선택 액션
    public void SetActionInteractionSelect(Action<string> dialogueAction, Action closeAction)
    {
        ActiveInteractionSelect(true);
        interactionSelect.SetAction(dialogueAction, closeAction);
        interactionSelect.SetDelay();
    }
    
    protected void SetActionInteractionSelect(Action<int> action, Action closeAction)
    {
        ActiveInteractionSelect(true);
        interactionSelect.SetAction(action, closeAction);
        interactionSelect.SetDelay();
    }
    
    public void SetInteractionSelectCloseAction()
    {
        ActiveInteractionSelect(false);
        Production.ControlEnabled = true;
        Services.Get<IPlayerParty>().Current.Body.WakeUp();
        isPlayerTouch = false;
    }
    
    // 선택지가 하나도 없으면 false
    public bool SpawnInteractionSelect(string npcId)
    {
        // NPC 의 대화 키가 선택지의 조건과 모두 맞아야 보인다 (조건이 비어 있으면 항상 보인다)
        var progress = Services.Get<INpcProgress>();
        var selectList = new List<DialogueChoiceData>();
        foreach (var choice in Services.Get<GameTables>().GetChoices(npcId))
        {
            var keys = TableParse.Split(choice.checkKey);
            var values = TableParse.Split(choice.checkKeyValue);
            var expected = new bool[values.Length];
            for (int i = 0; i < values.Length; i++)
                expected[i] = TableParse.Bool(values[i], false, choice.id);

            if (progress.Matches(npcId, keys, expected))
                selectList.Add(choice);
        }

        if (selectList.Count == 0)
            return false;

        if (!interactionSelect)
        {
            interactionSelect = SpawnInteraction(ConstValues.InteractionSelectUI, selectPos).GetComponent<InteractionSelect>();
            interactionSelect.gameObject.SetActive(false);
        }

        List<int> choiceIdxList = new List<int>();
        foreach (var select in selectList)
            choiceIdxList.Add(select.talk);

        List<string> idList = new List<string>();
        foreach (var select in selectList)
            idList.Add(select.id);

        interactionSelect.StartSetting(choiceIdxList, idList);
        return true;
    }
    
    protected void SpawnInteractionSelect(List<int> choiceIdxList)
    {
        if (!interactionSelect)
        {
            interactionSelect = SpawnInteraction(ConstValues.InteractionSelectUI, selectPos).GetComponent<InteractionSelect>();
            interactionSelect.gameObject.SetActive(false);
        }

        interactionSelect.StartSetting(choiceIdxList, null);
    }

    public void ActiveInteractionSelect(bool active)
    {
        if (interactionSelect)
        {
            interactionSelect.transform.position = selectPos.position;
            interactionSelect.gameObject.SetActive(active);
        }
    }
    
    // 오브젝트 소환
    public void SpawnEffect(string effectId, Vector2 pos)
    {
        var obj = Services.Get<IObjectPool>().Spawn(effectId, pos);
        
        var objectData = Services.Get<GameTables>().GetSpawnedObject(effectId);
        if (objectData != null)
        {
            var spawnedObject = obj.GetComponent<SpawnedObject>();
            if (!spawnedObject)
                spawnedObject = obj.AddComponent<SpawnedObject>();

            spawnedObject.Setup(objectData, transform.localScale.x);
            spawnedObject.Activate();
        }
    }
}
