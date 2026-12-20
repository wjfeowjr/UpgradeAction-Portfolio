// Room - 세이브 상태 동기화 / 반영
//
// InfoSetting() 이 639줄이라 무엇을 고치는지 읽기 어려웠다.
// 하는 일이 두 가지로 나뉘어 카테고리별로 분해했다.
//
//   SyncSaveSchema()   저장된 개수와 실제 배치된 오브젝트 개수를 맞춘다.
//                      룸 프리팹에 오브젝트를 추가/삭제하면 기존 세이브와 어긋나므로,
//                      개수를 비교해 모자라면 채우고 남으면 비운다.
//
//   ApplySavedState()  저장된 상태를 실제 오브젝트에 적용한다.
//                      이미 먹은 아이템은 숨기고, 연 상자는 열린 모습으로 둔다.

using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

public partial class Room
{
    // 룸에 배치된 오브젝트 중 해당 종류만 골라낸다.
    private List<RoomObject> GetRoomObjects(ERoomObjectType type)
    {
        var result = new List<RoomObject>();
        foreach (var roomObject in roomObjects)
        {
            if (roomObject.RoomObjectType == type)
                result.Add(roomObject);
        }
        return result;
    }

    // ---- 세이브 스키마 맞추기 ----
    private void SyncSaveSchema()
    {
        SyncProductTriggers();
        SyncEventNpc();
        SyncCustomObjects();
        SyncShortcuts();
        SyncSkillAndPassive();
        SyncTreasureBoxes();
        SyncAttributePoints();
        SyncPotions();
        SyncItems();
        SyncRelics();
        SyncElevators();
        SyncLockDoors();
    }

    // ---- 저장 상태를 씬에 반영 ----
    private void ApplySavedState()
    {
        ApplyProductState();
        ApplyNpcState();
        ApplyCustomObjectState();
        ApplySkillState();
        ApplyTreasureBoxState();
        ApplyAttributeState();
        ApplyPotionState();
        ApplyItemState();
        ApplyRelicState();
        ApplyElevatorState();
        ApplyLockDoorState();
        ApplyHiddenAreaState();
    }

    // 최초 연출 트리거 데이터 추가
    private void SyncProductTriggers()
    {
        var productIdxArray = roomsData.productIdx.Split(';');
        List<int> productIdxList = new List<int>();
        foreach (var productIdx in productIdxArray)
            productIdxList.Add(TableParse.Int(productIdx));
        if (roomInfo.roomProduct.Count < productTriggers.Length)
        {
            foreach (var productIdx in productIdxList)
            {
                RoomProduct roomProduct = new RoomProduct();
                roomProduct.idx = productIdx;
                roomProduct.count = 0;
                roomProduct.isFinish = false;
                roomInfo.roomProduct.Add(roomProduct);
            }
        }
        else if (roomInfo.roomProduct.Count > productTriggers.Length)
        {
            roomInfo.roomProduct.Clear();
        }
        // 연출 액션 넣기
        for (var i = 0; i < productTriggers.Length; i++)
        {
            int idx = i;
            productTriggers[i].SetAction(()=> 
            {
                ProductAction(productIdxList[idx]);
            });
        }
    }

    // 최초 이벤트가 있는 Npc 데이터 추가
    private void SyncEventNpc()
    {
        var eventNpcArray = roomsData.npc.Split('ㅗ');
        if (roomInfo.eventNpc.Count < eventNpcArray.Length)
        {
            if (!string.IsNullOrWhiteSpace(eventNpcArray[0]))
            {
                for (int i = 0; i < eventNpcArray.Length; i++)
                {
                    var npcArray = eventNpcArray[i].Split(';');
                    var npcId = npcArray[0];
                    var npcActive = TableParse.Bool(npcArray[1]);
                    
                    var eventNpc = new EventNpc()
                    {
                        id = npcId,
                        isActive = npcActive, 
                    };
                    roomInfo.eventNpc.Add(eventNpc);
                }
            }
        }
    }

    // 최초 커스텀 오브젝트 데이터 추가
    private void SyncCustomObjects()
    {
        var customObjectArray = roomsData.customObject.Split('ㅗ');
        if (roomInfo.customObject.Count < customObjectArray.Length)
        {
            if (!string.IsNullOrWhiteSpace(customObjectArray[0]))
            {
                for (int i = 0; i < customObjectArray.Length; i++)
                {
                    var objectArray = customObjectArray[i].Split(';');
                    var objectId = objectArray[0];
                    var obejectActive = TableParse.Bool(objectArray[1]);
                    
                    var customObject = new EventCustomObject()
                    {
                        id = objectId,
                        isActive = obejectActive, 
                    };
                    roomInfo.customObject.Add(customObject);
                }
            }
        }
    }

    // 최초 숏컷 데이터 추가
    private void SyncShortcuts()
    {
        if (roomInfo.shortCut.Count < shortCutObjects.Length)
        {
            foreach (var shortcutObject in shortCutObjects)
            {
                ShortCut addShortcut = new ShortCut();
                addShortcut.id = shortcutObject.name;
                addShortcut.type = shortcutObject.TypeString;
                addShortcut.isOpened = false;
                roomInfo.shortCut.Add(addShortcut);
            }
        }
        else if (shortCutObjects.Length == roomInfo.shortCut.Count)
        {
            for (int i = 0; i < roomInfo.shortCut.Count; i++)
            {
                if (roomInfo != null)
                {
                    if (roomInfo != null && roomInfo.shortCut[i].id != shortCutObjects[i].name)
                        roomInfo.shortCut[i].id = shortCutObjects[i].name;
                    
                    if (roomInfo.shortCut != null && roomInfo.shortCut[i].type != shortCutObjects[i].Type.ToString())
                        roomInfo.shortCut[i].type = shortCutObjects[i].Type.ToString();
                }
            }
        }
        else if (shortCutObjects.Length < roomInfo.shortCut.Count)
        {
            var newList = new List<ShortCut>();
            foreach (var shortCut in shortCutObjects)
            {
                var shortClass = roomInfo.shortCut.Find(x => x.id == shortCut.name);
                if(shortClass != null)
                    newList.Add(shortClass);
            }
            roomInfo.shortCut = newList;

        }
    }

    // 최초 맵에 놓인 스킬·패시브 데이터 추가
    private void SyncSkillAndPassive()
    {
        var skillArray = roomsData.skill.Split(';');
        if (roomInfo.skillAndPassive.Count < skillArray.Length)
        {
            if (!string.IsNullOrWhiteSpace(skillArray[0]))
            {
                roomInfo.skillAndPassive.Clear();
                for (var i = 0; i < roomSkillAndPassive.Length; i++)
                {
                    var skillAndPassive = new RoomObjectClass()
                    {
                        id = skillArray[i],
                        alreadyGet = false,
                    };
                    roomInfo.skillAndPassive.Add(skillAndPassive);
                }
            }
        }
        else if (skillArray.Length < roomInfo.skillAndPassive.Count)
        {
            roomInfo.skillAndPassive.Clear();
        }
    }

    // 최초 보물상자 데이터 추가
    private void SyncTreasureBoxes()
    {
        var treasureBoxArray = roomsData.treasureBox.Split('ㅗ');
        if (roomInfo.treasureBox.Count < treasureBoxArray.Length)
        {
            if (!string.IsNullOrWhiteSpace(treasureBoxArray[0]))
            {
                for (int i = 0; i < treasureBoxArray.Length; i++)
                {
                    var treasureArray = treasureBoxArray[i].Split(';');
                    var treasure = treasureArray[0];
                    var treasureCount = TableParse.Int(treasureArray[1]);
                    
                    var treasureBox = new RoomObjectClass()
                    {
                        id = treasure,
                        count = treasureCount,
                        alreadyGet = false, 
                    };
                    roomInfo.treasureBox.Add(treasureBox);
                }
            }
        }
        else if (treasureBoxArray.Length < roomInfo.treasureBox.Count)
        {
            roomInfo.treasureBox.Clear();
        }
    }

    // 최초 특성 포인트 데이터 추가
    private void SyncAttributePoints()
    {
        var attributeList = GetRoomObjects(ERoomObjectType.AttributePoint);
        if (roomInfo.attributePoint.Count < attributeList.Count)
        {
            for (int i = 0; i < attributeList.Count; i++)
            {
                var attributePoint = new RoomObjectClass()
                {
                    id = ConstValues.AttributePoint,
                    count = roomsData.attributePoint,
                    alreadyGet = false, 
                };
                roomInfo.attributePoint.Add(attributePoint);
            }
        }
        else if (roomInfo.attributePoint.Count > attributeList.Count)
        {
            roomInfo.attributePoint.Clear();
        }
    }

    // 최초 포션 데이터 추가
    private void SyncPotions()
    {
        var potionList = GetRoomObjects(ERoomObjectType.Potion);
        if (roomInfo.potion.Count < potionList.Count)
        {
            for (int i = 0; i < potionList.Count; i++)
            {
                var potion = new RoomObjectClass()
                {
                    id = ConstValues.Potion,
                    count = roomsData.potion,
                    alreadyGet = false, 
                };
                roomInfo.potion.Add(potion);
            }
        }
        else if (roomInfo.potion.Count > potionList.Count)
        {
            roomInfo.potion.Clear();
        }
    }

    // 최초 아이템 데이터 추가
    private void SyncItems()
    {
        if (!string.IsNullOrWhiteSpace(roomsData.item))
        {
            var itemArray = roomsData.item.Split('ㅗ');
            if (roomInfo.item.Count < itemArray.Length)
            {
                for (int i = 0; i < itemArray.Length; i++)
                {
                    var itemInfoArray = itemArray[i].Split(';');
                    var itemName = itemInfoArray[0];
                    var itemCount = TableParse.Int(itemInfoArray[1]);
                    
                    var item = new RoomObjectClass()
                    {
                        id = itemName,
                        count = itemCount,
                        alreadyGet = false,
                    };
                    roomInfo.item.Add(item);
                }
            }
            else if (roomInfo.item.Count > itemArray.Length)
            {
                roomInfo.item.Clear();
            }
            // 수가 같을 때
            else  if (roomInfo.item.Count == itemArray.Length)
            {
                if (roomInfo.item.Count > 0 && itemArray.Length > 0)
                {
                    var itemInfoArray = itemArray[0].Split(';');
                    if (roomInfo.item[0].id != itemInfoArray[0])
                    {
                        roomInfo.item[0].id = itemInfoArray[0];
                        roomInfo.item[0].alreadyGet = false;
                    }
                }
            }
            
            // 해당 아이템을 이미 가지고 있을 때는 비활성화
            foreach (var haveItem in Services.Get<IItemInventory>().Items)
            {
                foreach (var item in roomInfo.item)
                {
                    if (haveItem.id != item.id)
                        continue;
                    
                    item.alreadyGet = true;
                }
            }
        }
    }

    // 최초 유물 데이터 추가
    private void SyncRelics()
    {
        if (!string.IsNullOrWhiteSpace(roomsData.relic))
        {
            var relicArray = roomsData.relic.Split('ㅗ');
            if (roomInfo.relic.Count < relicArray.Length)
            {
                for (int i = 0; i < relicArray.Length; i++)
                {
                    var relicInfoArray = relicArray[i].Split(';');
                    var relicName = relicInfoArray[0];
                    var relicCount = TableParse.Int(relicInfoArray[1]);
                    
                    var relic = new RoomObjectClass()
                    {
                        id = relicName,
                        count = relicCount,
                        alreadyGet = false,
                    };
                    roomInfo.relic.Add(relic);
                }
            }
            else if (roomInfo.relic.Count > relicArray.Length)
            {
                roomInfo.relic.Clear();
            }
            // 수가 같을 때
            else  if (roomInfo.relic.Count == relicArray.Length)
            {
                if (roomInfo.relic.Count > 0 && relicArray.Length > 0)
                {
                    var relicInfoArray = relicArray[0].Split(';');
                    if (roomInfo.relic[0].id != relicInfoArray[0])
                    {
                        roomInfo.relic[0].id = relicInfoArray[0];
                        roomInfo.relic[0].alreadyGet = false;
                    }
                }
            }
            
            // 해당 유물을 이미 가지고 있을 때는 비활성화
            foreach (var haveRelic in Services.Get<IRelicInventory>().Owned)
            {
                foreach (var relic in roomInfo.relic)
                {
                    if (haveRelic != relic.id)
                        continue;
                    
                    relic.alreadyGet = true;
                }
            }
        }
    }

    // 최초 엘리베이터 데이터 추가
    private void SyncElevators()
    {
        if (roomInfo.elevators.Count < elevators.Length)
        {
            for (int i = 0; i < elevators.Length; i++)
            {
                int idx = i;

                var elevator = new ElevatorData()
                {
                    id = elevators[idx].name,
                    idx = elevators[idx].StartIndex,   // 최초 시작 인덱스 (엘리베이터별 설정)
                    startIdx = elevators[idx].StartIndex
                };
                roomInfo.elevators.Add(elevator);
            }
        }
        else if (elevators.Length < roomInfo.elevators.Count)
        {
            roomInfo.elevators.Clear();
        }
    }

    // 최초 잠긴 문 데이터 추가
    private void SyncLockDoors()
    {
        if (roomInfo.lockDoors.Count < lockDoors.Length)
        {
            for (int i = 0; i < lockDoors.Length; i++)
            {
                int idx = i;

                var door = new LockDoorData()
                {
                    id = lockDoors[idx].name,
                    isOpen = false
                };
                roomInfo.lockDoors.Add(door);
            }
        }
        else if (lockDoors.Length < roomInfo.lockDoors.Count)
        {
            roomInfo.lockDoors.Clear();
        }
    }

    // 연출이 끝났다면, 연출 트리거를 제거
    private void ApplyProductState()
    {
        for (int i = 0; i < roomInfo.roomProduct.Count; i++)
            productTriggers[i].gameObject.SetActive(!roomInfo.roomProduct[i].isFinish);
    }

    // NPC 활성화
    private void ApplyNpcState()
    {
        foreach (var person in npc)
        {
            var targetNpc = roomInfo.eventNpc.Find(x => x.id == person.name);
            if (targetNpc != null)
                person.gameObject.SetActive(targetNpc.isActive);
            
            person.SetInteractionAction();
            person.ResetGreeting();
        }
    }

    // 커스텀 오브젝트 활성화
    private void ApplyCustomObjectState()
    {
        foreach (var customObject in customObjects)
        {
            var targetObject = roomInfo.customObject.Find(x => x.id == customObject.name);
            if (customObject != null)
                customObject.gameObject.SetActive(targetObject.isActive);
        }
    }

    // 스킬 및 패시브를 획득했으면, 나오지 않게 조정
    private void ApplySkillState()
    {
        for (var i = 0; i < roomSkillAndPassive.Length; i++)
        {
            int idx = i;
            
            roomSkillAndPassive[i].SetSprite(roomInfo.skillAndPassive[idx].id, roomInfo.skillAndPassive[idx].alreadyGet);
            if (!roomInfo.skillAndPassive[idx].alreadyGet)
            {
                roomSkillAndPassive[i].SetAction(() =>
                {
                    roomInfo.skillAndPassive[idx].alreadyGet = true;
                    Rewards.Skill(roomInfo.skillAndPassive[idx].id);
                    FirstPickupGuide.Skill(ProductionStage).Forget();
                    Services.Get<ISaveService>().Save();
                });
            }
        }
    }

    // 보물상자를 열었으면, 열린 상태로 나오게 조정
    private void ApplyTreasureBoxState()
    {
        for (var i = 0; i < roomTreasureBox.Length; i++)
        {
            int idx = i;
            roomTreasureBox[i].SetInteractionAction();

            if (roomInfo.treasureBox[idx].alreadyGet)
            {
                roomTreasureBox[i].IsOpen = true;
            }
            else
            {
                roomTreasureBox[i].SetAction(() =>
                {
                    roomTreasureBox[idx].OpenProduct();
                    roomTreasureBox[idx].ReduceInteractionObject();
                    roomInfo.treasureBox[idx].alreadyGet = true;
                    // 상자에서는 골드만 나온다
                    if (roomInfo.treasureBox[idx].id == ConstValues.Gold)
                        Rewards.Gold(roomInfo.treasureBox[idx].count, roomTreasureBox[idx].transform.position);

                    Services.Get<ISaveService>().Save();
                });
            }
        }
    }

    // 획득한 특성 포인트 숨김
    private void ApplyAttributeState()
    {
        var attributeList = GetRoomObjects(ERoomObjectType.AttributePoint);

        // 특성 포인트를 얻었다면, 비활성화
        for (var i = 0; i < attributeList.Count; i++)
        {
            int idx = i;

            if (roomInfo.attributePoint[idx].alreadyGet)
            {
                attributeList[idx].gameObject.SetActive(false);
            }
            else
            {
                attributeList[idx].SetInteractionAction();
                attributeList[idx].SetAction(() =>
                {
                    attributeList[idx].IsGet = true;
                    roomInfo.attributePoint[idx].alreadyGet = true;
                    attributeList[idx].ReduceInteractionObject();
                    attributeList[idx].SpawnEffect(ConstValues.GetAttributeEffect, attributeList[idx].transform.position);
                    Rewards.AttributePoint(roomInfo.attributePoint[idx].count);
                    FirstPickupGuide.AttributePoint(ProductionStage).Forget();
                    Services.Get<ISaveService>().Save();
                });
            }
        }
    }
    
    // 포션을 얻었다면, 비활성화
    private void ApplyPotionState()
    {
        var potionList = GetRoomObjects(ERoomObjectType.Potion);
        
        for (var i = 0; i < potionList.Count; i++)
        {
            int idx = i;
        
            if (roomInfo.potion[idx].alreadyGet)
            {
                potionList[idx].gameObject.SetActive(false);
            }
            else
            {
                potionList[idx].SetInteractionAction();
                potionList[idx].SetAction(() =>
                {
                    potionList[idx].IsGet = true;
                    roomInfo.potion[idx].alreadyGet = true;
                    potionList[idx].ReduceInteractionObject();
                    potionList[idx].SpawnEffect(ConstValues.GetPotionEffect, potionList[idx].transform.position);
                    Rewards.Potion();
                    FirstPickupGuide.Potion(ProductionStage).Forget();
                    Services.Get<ISaveService>().Save();
                });
            }
        }
    }
    
    // 아이템을 얻었으면, 그 아이템은 비활성화
    private void ApplyItemState()
    {
        var itemList = GetRoomObjects(ERoomObjectType.Item);
        for (var i = 0; i < itemList.Count; i++)
        {
            int idx = i;
            
            if (roomInfo.item[idx].alreadyGet)
            {
                itemList[idx].gameObject.SetActive(false);
            }
            else
            {
                itemList[idx].SetInteractionAction();
                itemList[idx].SetSprite(roomInfo.item[idx].id);
                itemList[idx].SetAction(() =>
                {
                    itemList[idx].IsGet = true;
                    roomInfo.item[idx].alreadyGet = true;
                    itemList[idx].ReduceInteractionObject();
                    itemList[idx].SpawnEffect(ConstValues.GetItemEffect, itemList[idx].transform.position);
                    switch (roomInfo.item[idx].id)
                    {
                        case ConstValues.SaveTravel:
                            Services.Get<IPopupService>().WarnAsync(Services.Get<ILocalization>().GetTalk(30218), 3.5f).Forget();
                            break;
                        case ConstValues.WingedBoots:
                            Services.Get<IPopupService>().WarnAsync(Services.Get<ILocalization>().GetTalk(30219), 3.5f).Forget();
                            break;
                    }
                    Rewards.Item(roomInfo.item[idx].id, roomInfo.item[idx].count);
                    Services.Get<ISaveService>().Save();
                });
            }
        }
    }
    
    // 유물을 얻었으면, 그 유물은 비활성화
    private void ApplyRelicState()
    {
        var relicList = GetRoomObjects(ERoomObjectType.Relic);
        for (var i = 0; i < relicList.Count; i++)
        {
            int idx = i;

            if (roomInfo.relic[idx].alreadyGet)
            {
                relicList[idx].gameObject.SetActive(false);
            }
            else
            {
                relicList[idx].SetInteractionAction();
                relicList[idx].SetSprite(roomInfo.relic[idx].id);
                relicList[idx].SetAction(() =>
                {
                    relicList[idx].IsGet = true;
                    roomInfo.relic[idx].alreadyGet = true;
                    relicList[idx].ReduceInteractionObject();
                    relicList[idx].SpawnEffect(ConstValues.GetRelicEffect, relicList[idx].transform.position);
                    Rewards.Relic(roomInfo.relic[idx].id);
                    FirstPickupGuide.Relic(ProductionStage).Forget();
                    Services.Get<ISaveService>().Save();
                });
            }
        }
    }

    // 엘리베이터 위치 복원
    private void ApplyElevatorState()
    {
        // 엘리베이터
        for (int i = 0; i < roomInfo.elevators.Count; i++)
        {
            int idx = i;

            // 기존 세이브 보정 + 프리팹의 startIndex 변경 반영: 시작 인덱스를 항상 최신으로 유지
            roomInfo.elevators[idx].startIdx = elevators[i].StartIndex;

            elevators[i].SetUpDown(roomInfo.elevators[idx].idx);
            elevators[i].PosSetting();
            elevators[i].SetInteractionAction();
            elevators[i].SetLeverAction();
            
            // 출발
            elevators[i].SetAction(() =>
            {
                elevators[idx].ReduceInteractionObject();
            });
            
            // 도착
            elevators[i].SetSaveAction(() =>
            {
                roomInfo.elevators[idx].idx = elevators[idx].TargetIdx;
                elevators[idx].MovingStop().Forget();
            });
        }
    }

    // 잠긴 문 상태 복원
    private void ApplyLockDoorState()
    {
        // 잠긴 문
        for (int i = 0; i < roomInfo.lockDoors.Count; i++)
        {
            int idx = i;
            lockDoors[i].SetOpen(roomInfo.lockDoors[idx].isOpen);

            if (lockDoors[i].IsOpen)
            {
                lockDoors[i].DeleteDoor();
            }
            else
            {
                lockDoors[i].SetOpenProduct(() =>
                {
                    OpenDoor(idx, lockDoors[idx].KeyId, () => lockDoors[idx].OpenAction()).Forget();
                });
                lockDoors[i].SetOpenAction(() =>
                {
                    // 열쇠를 가지고 있는 경우
                    if ((Services.Get<IItemInventory>().CountOf(lockDoors[idx].KeyId) > 0))
                    {
                        lockDoors[idx].OpenDoor();
                    }
                    // 열쇠가 없는 경우
                    else
                    {
                        lockDoors[idx].LockMessage().Forget();
                    }
                });
                lockDoors[i].SetInteractionAction();
            }
        }
    }

    // 숨겨진 구역 복원
    private void ApplyHiddenAreaState()
    {
        // 가이드 오브젝트
        foreach (var guideObject in guideObjects)
            guideObject.Setting();
    }
}