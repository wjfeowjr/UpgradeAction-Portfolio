using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class PortalObject : InteractionController
{
    [SerializeField] private Transform playerPos;
    [SerializeField] private GameObject minimapObject;
    [SerializeField] private AudioSource myAudioSource;
    [SerializeField] private string targetRoom;

    private float volume;

    public Transform PlayerPos => playerPos;
    public Vector2 ColSize => GetComponent<BoxCollider2D>().size;
    public GameObject MinimapObject => minimapObject;

    private void Awake()
    {
        volume = myAudioSource.volume;
    }

    private void OnEnable()
    {
        myAudioSource.volume = volume;
    }

    public void SetPortalAction(Action action)
    {
        SetInteractionAction(action, 30018, InputNames.MoveUp);
    }

    public void SetParents(Transform targetTransform)
    {
        minimapObject.transform.SetParent(targetTransform);
    }

    public void SoundActive(bool active)
    {
        if (active)
            myAudioSource.volume = volume;
        else
            myAudioSource.volume = 0;
    }

    // 발견한 포탈 목록을 패스트 트래블 UI로 띄우고, Enter 선택 시 RoomNavigator 로 이동
    public void SpawnFastTravel()
    {
        // 포탈이 발견된 방들을 RoomArray(idx) 순서대로 수집
        var portalRooms = Services.Get<IRoomWorld>().GetPortalRooms();
        var targetPositions = new List<Vector3>();
        var placeNames = new List<string>();
        var roomIds = new List<string>();
        var startIndex = 0;
        for (int i = 0; i < portalRooms.Count; i++)
        {
            targetPositions.Add(portalRooms[i].PortalObject.transform.position);
            placeNames.Add(portalRooms[i].Place);
            roomIds.Add(portalRooms[i].Id);

            // 현재 포탈(this)이 있는 방에서 시작
            if (portalRooms[i].PortalObject == this)
                startIndex = i;
        }

        Services.Get<IPopupService>().OpenFastTravel(new PopupFastTravelModel
        {
            targetPositions = targetPositions,
            placeNames = placeNames,
            startIndex = startIndex,
            miniMapCamera = Services.Get<IRoomWorld>().MinimapCamera,
            // 팝업이 닫힌 뒤에 선택지 상태와 조작을 복구한다
            closeAction = SetInteractionSelectCloseAction,
            // 조작 복구는 RoomNavigator.TravelAsync 쪽에서 한다
            selectAction = index => Services.Get<IRoomNavigator>().TravelAsync(roomIds[index], ETravelArrival.Portal).Forget(),
        });
    }

}
