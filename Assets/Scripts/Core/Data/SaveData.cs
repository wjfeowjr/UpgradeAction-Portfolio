// 세이브 파일에 저장되는 최상위 데이터

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    // 세이브 구조 버전 (SaveMigrator 가 판단한다)
    public int version;

    // 슬롯 선택 화면용 요약 (각 시스템이 저장할 때 채운다)
    public SaveProfile profile = new SaveProfile();

    public int additionPotionCount;


    // 마지막 저장 시각 (UTC, ISO 8601 round-trip 포맷)
    public string lastSavedAt;

    public bool firstGetSkill;
    public bool firstGetAttribute;
    public bool firstGetPotion;
    public bool firstGetRelic;
    public bool firstDamaged;
    public bool firstPortal;

    // 위시리스트 유도(데모 마지막 구역 세이브 포인트)를 이미 띄웠는지
    public bool isWishlistShown;

    // 전체 보스 수 (모든 Room의 bosses 배열 크기 합)
    public int bossCount;
    // 처치한 보스 수 (보스방/미니보스방의 첫 연출이 끝난 방의 bosses 크기 합)
    public int curBossCount;

    // 함께 다니는 캐릭터와 교체 순서 ([0] 이 현재 캐릭터). PartyRoster 가 읽고 쓴다.
    public PartySaveData party = new PartySaveData();


    // 아래 섹션은 각 진행 서비스가 ISaveParticipant 로 읽고 쓴다
    public EquipmentSaveData equipment = new EquipmentSaveData();
    public WalletSaveData wallet = new WalletSaveData();
    public ItemSaveData items = new ItemSaveData();
    public NpcSaveData npcs = new NpcSaveData();
    public ProgressionData progress = new ProgressionData();
    public RelicSaveData relics = new RelicSaveData();
    public RoomSaveData rooms = new RoomSaveData();
}
