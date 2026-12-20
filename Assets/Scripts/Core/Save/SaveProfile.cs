// 세이브 슬롯 선택 화면에 보여 줄 요약 (장소 · 골드 · 파티)
// 각 값은 해당 시스템(재화 · 파티 · 스테이지)이 ISaveParticipant 로 저장할 때 채운다.

using System;
using System.Collections.Generic;

[Serializable]
public class SaveProfile
{
    public int placeTalk;                            // 마지막 장소 이름 (Talk idx). 0 이면 베이스캠프.
    public int gold;
    public List<string> party = new List<string>();  // 캐릭터 id (얼굴 스프라이트 이름의 앞부분)
}
