// JSON 테이블 한 행의 구조 (Resources/JsonFolder/*.json)
// 필드 이름은 JSON 키와 같아야 한다. JsonUtility 는 public 필드만 읽는다.
// 여기에는 지금 쓰는 테이블만 둔다. 다른 테이블은 그 시스템을 옮길 때 추가한다.

using System;
using System.Collections.Generic;

[Serializable]
public class AnimationsData
{
    public string id;
    public string caster;
    public bool canFlip;
    public bool canMove;
    public float moveRatio;
}

[Serializable]
public class AttackData
{
    public string id;
    public string effectType;
    public float effectTime;
    public string deBuff;
    public string deBuffPercent;
    public string deBuffTime;
    public bool ignoreSuperArmor;
    public bool ignoreImmortal;
    public bool respawnAttack;
    public bool destroyProjectile;
    public bool continuous;
    public float continuousDelay;
    public bool duplicate;
    public string directionType;
    public int coefficient;
    public int criticalChance;
    public int stagger;
    public int gainResource;
    public float knockBack;
    public string upperPower;
    public int customDir;
    public float colliderTime;
    public string hitShake;
    public float shakeTime;
    public string hitEffectId;
}

[Serializable]
public class BuffData
{
    public string id;
    public string buffType;
    public string buffPos;
}

[Serializable]
public class MissileData
{
    public string id;
    public string type;
    public float speed;
    public float limitLength;
    public string hitTag;
    public string spawnObject;
    public bool hitSpawn;
    public bool afterImage;
}

[Serializable]
public class GrenadeData
{
    public string id;
    public string minForce;     // "x;y"
    public string maxForce;     // "x;y"
    public float timer;         // 이 시간 전에는 지형에 닿아도 터지지 않는다
    public bool spinGrenade;
    public bool dirObject;      // 시전자가 왼쪽을 보면 x 를 뒤집는다
    public string hitTag;
    public string spawnObject;
}

// 몬스터. 여러 값이 들어가는 칸은 ';' 로, 패턴별 · 페이지별 묶음은 'ㅗ' 로 나눈다 (MonsterProfile 이 해석한다).
[Serializable]
public class MonsterData
{
    public string id;
    public int talk;
    public string bodyType;
    public int hp;
    public int power;
    public int defence;
    public float moveSpeed;
    public float attackSpeed;
    public float criticalChance;
    public float criticalDamage;
    public int gold;
    public float weight;
    public int stagger;
    public float staggerTime;

    public bool standMotion;      // 원거리형: 첫 패턴 범위 안이면 멈춰 서서 공격
    public float appearDelay;
    public float firstCoolTime;
    public float globalCoolTime;
    public string attackRange;    // 패턴별 "x;y" 를 'ㅗ' 로 나열
    public string agroRange;
    public string jumpRange;
    public string dropRange;
    public string coolTime;       // 패턴별
    public string priority;       // 패턴별 (-1 이면 사용 안 함)
    public string pageHp;         // 페이지별 체력 % 기준
    public string pagePattern;    // 페이지별 쓸 패턴 번호를 'ㅗ' 로 나열
    public float traceLength;
    public bool hovering;
    public string hoveringHeight;
    public float hoveringSpeed;
    public float customPatrol;
    public string appearShake;
    public string appearEffect;
    public string dyingMiniEffect;
    public string dyingEffect;
}

// 문구 (언어별)
[Serializable]
public class TalkData
{
    public int idx;
    public string kr;
    public string en;
    public string ja;
    public string cn;
    public string tw;
    public string es;
    public string ru;
    public string pt;
}

[Serializable]
public class PassiveData
{
    public string id;
    public int valueResource;
    public string resourceStat;
    public int resourceValue;
    public string resourceUnit;
    public int getBuffResource;
    public float buffTime;
    public string buffId;
    public int buffValue;
    public string buffUnit;
    public int penaltyValue;
    public int passiveName;
    public int passiveExplain;
}

[Serializable]
public class PlayerData
{
    public string id;
    public int talk;
    public string bodyType;
    public int hp;
    public int power;
    public int defence;
    public float moveSpeed;
    public float attackSpeed;
    public float criticalChance;
    public float criticalDamage;
    public float weight;
    public int stagger;
    public float staggerTime;

    public string passive;
    public int resource;
    public float jumpHeight;
}

[Serializable]
public class SkillData
{
    public string id;
    public string type;
    public string caster;
    public string coolTime;
    public string buffName;
    public string buffValue;
    public float buffTime;
    public int buffCount;
    public float skillSpeed;
    public string skillArmor;
    public int talk;
    public int explainTalk;
}

// 아레나 몬스터 한 마리. 같은 id 의 줄이 모여 한 아레나가 되고, round 순서대로 나온다.
// posIdx: 아레나의 몬스터 등장 위치 번호, range: 등장 위치에서 좌우로 흩어지는 거리
// firstWave: 그 라운드의 첫 몬스터 줄. 이 줄의 triggerCount 가 라운드의 등장 조건이다.
// triggerCount: 앞 라운드에 살아 있는 몬스터가 이 수까지 줄면 이 라운드가 나온다 (0 이면 모두 죽었을 때)
[Serializable]
public class ArenaData
{
    public string id;
    public int round;
    public string monster;
    public int posIdx;
    public float range;
    public bool firstWave;
    public int triggerCount;
}

// 아이템 (유물 포함). 이름 · 설명은 Talk idx.
[Serializable]
public class ItemData
{
    public string id;
    public int name;
    public int explain;
    public string rank;  // Normal, Rare
    public string type;  // Normal, Relic
}

// 유물 능력치. stat 과 value 는 ';' 로 짝을 맞춘다 (Power;Defence / 4;3).
[Serializable]
public class RelicData
{
    public string id;
    public string stat;
    public string value;
    public string specialValue;
}

// 스킬 특성. 숫자와 빈 문자열이 섞인 칸(objectCount, upgradeValue)은 문자열로 받는다.
// 여러 값은 ';' 로 구분한다 (passiveId, upgradeId, upgradeValue).
[Serializable]
public class SkillAttributeData
{
    public string id;
    public string skill;         // 이 특성이 붙는 스킬
    public string targetObject;  // 비어 있지 않으면 그 공격 오브젝트에만 수치가 붙는다
    public int cost;
    public string passiveId;
    public string addObjectId;
    public string objectId;
    public string objectCount;
    public string upgradeId;
    public string upgradeValue;
    public string buffId;
    public string deBuffId;
    public float buffTime;
    public int buffValue;
    public int talk;
    public int explainTalk;
    public int firstLock;        // 1 이면 처음에는 잠겨 있다
}

[Serializable]
public class SpawnedObjectData
{
    public string id;
    public bool xFlip;
    public bool yFlip;
    public bool zFlip;
    public bool tracePos;
    public bool timeScale;
    public string basicPosition;
    public string flipPosition;
    public string basicAngle;
    public string flipAngle;
    public float objectTime;
    public string sound;
    public float soundVolume;
    public string cameraShake;
    public float shakeTime;
    // 레이저 각도
    public string laserAngle;
    public string flipLaserAngle;
}

// JSON 최상위는 { "테이블이름": [ ... ] } 형태라 테이블마다 감싸는 클래스가 필요하다
[Serializable] public class AnimationsDataList { public List<AnimationsData> Animations; }
// NPC. 여러 값이 들어가는 칸은 ';' 로 나눈다 (dialogKey, questItemId, questItemCount).
// firstDialog 가 있으면 처음 말을 걸 때 "{id}_First" 대화 묶음이 한 번 나온다.
[Serializable]
public class NpcData
{
    public string id;
    public int talk;
    public string firstDialog;
    public string startDialog;      // 말을 걸면 선택지 전에 나오는 첫마디 (Dialogue id)
    public string dialogKey;        // 세이브에 기록하는 대화 진행 키들
    public string questItemId;
    public string questItemCount;
    public string questClearChoice; // 재료를 다 모았을 때 바로 나오는 대화 묶음
}

// 대사 한 줄. 같은 choiceGroupId 의 줄이 표 순서대로 이어진다.
// checkKey/checkKeyValue: 대화 키가 그 값일 때만 나온다. endEvent: 이 줄이 끝나면 일어나는 일 (GetSkill, QuestClear, ...)
[Serializable]
public class DialogueData
{
    public string id;
    public string speaker;       // Npc id 또는 캐릭터 id (Berserker ...)
    public int talk;
    public bool isEnd;
    public string choiceGroupId;
    public string speechFrame;   // SpeechFrame1 ~ 3
    public string poseCharacter; // ';' 로 여러 명
    public string speechPose;    // poseCharacter 와 짝
    public string sound;
    public string cameraShake;   // "x;y"
    public float shakeTime;
    public string checkKey;
    public bool checkKeyValue;
    public string endEvent;
    public string reward;
}

// NPC 선택지. id 가 "Open_상점id" 면 상점을 연다.
// checkKey/checkKeyValue: ';' 로 짝을 맞춘 대화 키 조건 (모두 맞아야 보인다)
[Serializable]
public class DialogueChoiceData
{
    public string id;
    public string npc;
    public int talk;
    public string checkKey;
    public string checkKeyValue;
}

// 상점 상품
[Serializable]
public class StoreItemData
{
    public string id;
    public string storeId;
    public int cost;
}

[Serializable] public class AttackDataList { public List<AttackData> Attack; }
[Serializable] public class BuffDataList { public List<BuffData> Buff; }
[Serializable] public class GrenadeDataList { public List<GrenadeData> Grenade; }
[Serializable] public class TalkDataList { public List<TalkData> Talk; }
[Serializable] public class MonsterDataList { public List<MonsterData> Monster; }
[Serializable] public class MissileDataList { public List<MissileData> Missile; }
[Serializable] public class PassiveDataList { public List<PassiveData> Passive; }
[Serializable] public class PlayerDataList { public List<PlayerData> Player; }
[Serializable] public class SkillDataList { public List<SkillData> Skill; }
[Serializable] public class SkillAttributeDataList { public List<SkillAttributeData> SkillAttribute; }
[Serializable] public class ItemDataList { public List<ItemData> Item; }
[Serializable] public class ArenaDataList { public List<ArenaData> Arena; }
[Serializable] public class RelicDataList { public List<RelicData> Relic; }
[Serializable] public class SpawnedObjectDataList { public List<SpawnedObjectData> SpawnedObject; }
[Serializable] public class NpcDataList { public List<NpcData> Npc; }
[Serializable] public class DialogueDataList { public List<DialogueData> Dialogue; }
[Serializable] public class DialogueChoiceDataList { public List<DialogueChoiceData> DialogueChoice; }
[Serializable] public class StoreItemDataList { public List<StoreItemData> StoreItem; }
