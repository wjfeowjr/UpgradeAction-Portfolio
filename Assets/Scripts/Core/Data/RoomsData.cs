// 방 테이블 (Rooms.json) 한 줄

using System;
using System.Collections.Generic;

[Serializable]
public class RoomsData
{
    public string id;
    public string productIdx;
    public string npc;
    public string customObject;
    public string skill;
    public string treasureBox;
    public int attributePoint;
    public string relic;
    public int potion;
    public string item;
    public string namedMonster;
    public string bgSprite;
    public bool bgDeco;
    public string bgm;
    public string place;
}

[Serializable]
public class RoomsDataList
{
    public List<RoomsData> Rooms;
}
