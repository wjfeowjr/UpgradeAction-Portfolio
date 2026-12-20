// Battle 씬의 방 전체 (RoomManager 가 씬에 있는 동안 등록된다)
// 현재 방과 방 이동은 IRoomNavigator 가 맡는다.

using System.Collections.Generic;
using UnityEngine;

public interface IRoomWorld
{
    Camera MainCamera { get; }

    // 플레이어를 따라가는 카메라 (연출이 SetTarget 으로 잠시 다른 곳을 비춘다)
    FollowCamera FollowCamera { get; }

    // 미니맵 카메라
    Transform MinimapCamera { get; }

    // 방 배경 · 방에 놓인 아이템 · 스킬 그림 (배경 · UI 아틀라스)
    Sprite GetSprite(string spriteName);

    // TotalRoom 의 배치 순서
    Room[] RoomArray { get; }

    // 세이브 포인트 · 발견한 포탈이 있는 방 (빠른 이동 목록)
    List<Room> GetSavePointRooms();
    List<Room> GetPortalRooms();

    // 세이브할 때 모든 방의 몬스터를 되살린다
    void ReviveAllMonsters();

    // 배경 그림과 장식 (연출이 밤 숲으로 바꿨다가 되돌린다)
    void SetBackground(string spriteName, bool showDeco);

    // 카메라를 현재 플레이어 위치로 바로 옮긴다
    void SnapCamera();

    // 지역 이름 표시를 켠다
    void ShowPlaceName();
}
