using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class SaveObject : InteractionController
{
    [SerializeField] private Transform savePointPos;
    [SerializeField] private GameObject minimapObject;

    public Transform SavePointPos => savePointPos;
    public Vector2 ColSize => GetComponent<BoxCollider2D>().size;
    public GameObject MinimapObject => minimapObject;

    public void SetSaveAction(Action action)
    {
        SetInteractionAction(action, 30002, InputNames.MoveUp);
    }
    
    public void SetFastTravelAction()
    {
        ActiveInteractionObject(false);
        SetActionInteractionSelect(SetAction, SetInteractionSelectCloseAction);
    }

    private void SetAction(int idx)
    {
        switch (idx)
        {
            case 0:
                SpawnFastTravel();
                break;

            case 1:
                SetInteractionSelectCloseAction();
                break;
        }
    }

    private void SpawnFastTravel()
    {
        // 세이브 포인트가 활성화된 방들을 RoomArray(idx) 순서대로 수집
        var savePointRooms = Services.Get<IRoomWorld>().GetSavePointRooms();
        var targetPositions = new List<Vector3>();
        var placeNames = new List<string>();
        var roomIds = new List<string>();
        var startIndex = 0;
        for (int i = 0; i < savePointRooms.Count; i++)
        {
            targetPositions.Add(savePointRooms[i].SaveObject.transform.position);
            placeNames.Add(savePointRooms[i].Place);
            roomIds.Add(savePointRooms[i].Id);

            // 현재 상호작용 중인 세이브 포인트(this)에서 시작
            if (savePointRooms[i].SaveObject == this)
                startIndex = i;
        }

        // 선택지를 숨기고 패스트 트래블 팝업을 띄운다
        ActiveInteractionSelect(false);

        Services.Get<IPopupService>().OpenFastTravel(new PopupFastTravelModel
        {
            targetPositions = targetPositions,
            placeNames = placeNames,
            startIndex = startIndex,
            miniMapCamera = Services.Get<IRoomWorld>().MinimapCamera,
            // 팝업이 닫힌 뒤에 선택지 상태와 조작을 복구한다
            closeAction = SetInteractionSelectCloseAction,
            // 조작 복구는 RoomNavigator.TravelAsync 쪽에서 한다
            selectAction = index => Services.Get<IRoomNavigator>().TravelAsync(roomIds[index], ETravelArrival.SavePoint).Forget(),
        });
    }


    public void SetSelectAction()
    {
        List<int> selectIdx = new List<int>
        {
            25400,
            25401
        };
        SpawnInteractionSelect(selectIdx);
    }

    public void SetParents(Transform targetTransform)
    {
        minimapObject.transform.SetParent(targetTransform);
    }
}
