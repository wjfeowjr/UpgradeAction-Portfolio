// 정적 데이터 테이블 (읽기 전용)
// 게임 시작 시 한 번 읽고, id 로 조회할 수 있게 사전을 만든다.
// 조회는 반드시 Get* 메서드로 한다. 리스트를 Find 로 훑지 않는다.

using System;
using System.Collections.Generic;
using UnityEngine;

public class GameTables
{
    private const string Folder = "JsonFolder/";

    private readonly Dictionary<string, AttackData> attackById;
    private readonly Dictionary<string, BuffData> buffById;
    private readonly Dictionary<string, GrenadeData> grenadeById;
    private readonly Dictionary<string, RoomsData> roomById;
    private readonly Dictionary<string, ItemData> itemById;
    private readonly Dictionary<string, MissileData> missileById;
    private readonly Dictionary<string, MonsterData> monsterById;
    private readonly Dictionary<int, TalkData> talkByIdx = new Dictionary<int, TalkData>();
    private readonly Dictionary<string, PassiveData> passiveById;
    private readonly Dictionary<string, PlayerData> playerById;
    private readonly Dictionary<string, SkillData> skillById;
    private readonly Dictionary<string, SpawnedObjectData> spawnedObjectById;
    private readonly Dictionary<string, List<ArenaData>> arenaById = new Dictionary<string, List<ArenaData>>();
    private readonly Dictionary<string, NpcData> npcById;
    private readonly Dictionary<string, DialogueData> dialogueById;
    private readonly Dictionary<string, List<DialogueData>> dialogueByGroup = new Dictionary<string, List<DialogueData>>();
    private readonly Dictionary<string, List<DialogueChoiceData>> choicesByNpc = new Dictionary<string, List<DialogueChoiceData>>();
    private readonly Dictionary<string, List<StoreItemData>> storeItemsByStore = new Dictionary<string, List<StoreItemData>>();
    private readonly Dictionary<string, StoreItemData> storeItemById;

    // 순회가 필요한 테이블 (캐릭터별 필터링)
    public IReadOnlyList<AnimationsData> Animations { get; }
    public IReadOnlyList<SkillData> Skills { get; }
    public IReadOnlyList<SkillAttributeData> SkillAttributes { get; }
    public IReadOnlyList<RelicData> Relics { get; }

    public GameTables()
    {
        Animations = Load<AnimationsDataList>("Animations")?.Animations ?? new List<AnimationsData>();
        Skills = Load<SkillDataList>("Skill")?.Skill ?? new List<SkillData>();
        SkillAttributes = Load<SkillAttributeDataList>("SkillAttribute")?.SkillAttribute ?? new List<SkillAttributeData>();
        Relics = Load<RelicDataList>("Relic")?.Relic ?? new List<RelicData>();

        attackById = Index(Load<AttackDataList>("Attack")?.Attack, x => x.id, nameof(AttackData));
        buffById = Index(Load<BuffDataList>("Buff")?.Buff, x => x.id, nameof(BuffData));
        grenadeById = Index(Load<GrenadeDataList>("Grenade")?.Grenade, x => x.id, nameof(GrenadeData));
        itemById = Index(Load<ItemDataList>("Item")?.Item, x => x.id, nameof(ItemData));
        foreach (var talk in Load<TalkDataList>("Talk")?.Talk ?? new List<TalkData>())
            talkByIdx.TryAdd(talk.idx, talk);
        monsterById = Index(Load<MonsterDataList>("Monster")?.Monster, x => x.id, nameof(MonsterData));
        missileById = Index(Load<MissileDataList>("Missile")?.Missile, x => x.id, nameof(MissileData));
        passiveById = Index(Load<PassiveDataList>("Passive")?.Passive, x => x.id, nameof(PassiveData));
        playerById = Index(Load<PlayerDataList>("Player")?.Player, x => x.id, nameof(PlayerData));
        skillById = Index((List<SkillData>)Skills, x => x.id, nameof(SkillData));
        spawnedObjectById = Index(Load<SpawnedObjectDataList>("SpawnedObject")?.SpawnedObject, x => x.id, nameof(SpawnedObjectData));

        npcById = Index(Load<NpcDataList>("Npc")?.Npc, x => x.id, nameof(NpcData));
        var dialogues = Load<DialogueDataList>("Dialogue")?.Dialogue ?? new List<DialogueData>();
        dialogueById = Index(dialogues, x => x.id, nameof(DialogueData));
        GroupBy(dialogues, x => x.choiceGroupId, dialogueByGroup);
        GroupBy(Load<DialogueChoiceDataList>("DialogueChoice")?.DialogueChoice, x => x.npc, choicesByNpc);
        var storeItems = Load<StoreItemDataList>("StoreItem")?.StoreItem ?? new List<StoreItemData>();
        storeItemById = Index(storeItems, x => x.id, nameof(StoreItemData));
        GroupBy(storeItems, x => x.storeId, storeItemsByStore);

        roomById = Index(Load<RoomsDataList>(ConstValues.Rooms)?.Rooms, x => x.id, nameof(RoomsData));

        // 아레나는 한 id 에 여러 줄 (몬스터마다 한 줄)
        foreach (var row in Load<ArenaDataList>("Arena")?.Arena ?? new List<ArenaData>())
        {
            if (!arenaById.TryGetValue(row.id, out var rows))
                arenaById[row.id] = rows = new List<ArenaData>();
            rows.Add(row);
        }
    }

    public AttackData GetAttack(string id) => Get(attackById, id);
    public BuffData GetBuff(string id) => Get(buffById, id);
    public GrenadeData GetGrenade(string id) => Get(grenadeById, id);
    public RoomsData GetRoom(string id) => Get(roomById, id);
    public ItemData GetItem(string id) => Get(itemById, id);
    public MonsterData GetMonster(string id) => Get(monsterById, id);
    public TalkData GetTalk(int idx) => talkByIdx.TryGetValue(idx, out var talk) ? talk : null;
    public MissileData GetMissile(string id) => Get(missileById, id);
    public PassiveData GetPassive(string id) => Get(passiveById, id);
    public PlayerData GetPlayer(string id) => Get(playerById, id);
    public SkillData GetSkill(string id) => Get(skillById, id);
    public SpawnedObjectData GetSpawnedObject(string id) => Get(spawnedObjectById, id);
    public IReadOnlyList<ArenaData> GetArena(string id) => Get(arenaById, id) ?? (IReadOnlyList<ArenaData>)Array.Empty<ArenaData>();
    // 구역의 방 칸들 (slot 순서). 없는 구역이면 빈 목록
    public NpcData GetNpc(string id) => Get(npcById, id);
    public DialogueData GetDialogue(string id) => Get(dialogueById, id);
    public StoreItemData GetStoreItem(string id) => Get(storeItemById, id);

    // 대화 묶음의 줄들 (표 순서)
    public IReadOnlyList<DialogueData> GetDialogueGroup(string choiceGroupId) => Get(dialogueByGroup, choiceGroupId) ?? (IReadOnlyList<DialogueData>)Array.Empty<DialogueData>();
    // NPC 의 선택지 (표 순서)
    public IReadOnlyList<DialogueChoiceData> GetChoices(string npcId) => Get(choicesByNpc, npcId) ?? (IReadOnlyList<DialogueChoiceData>)Array.Empty<DialogueChoiceData>();
    // 상점의 상품 (표 순서)
    public IReadOnlyList<StoreItemData> GetStoreItems(string storeId) => Get(storeItemsByStore, storeId) ?? (IReadOnlyList<StoreItemData>)Array.Empty<StoreItemData>();

    private static T Load<T>(string fileName) where T : class
    {
        var text = Resources.Load<TextAsset>(Folder + fileName);
        if (!text)
        {
            Debug.LogError($"[GameTables] Resources/{Folder}{fileName}.json 을 찾을 수 없습니다.");
            return null;
        }

        return JsonUtility.FromJson<T>(text.text);
    }

    // 한 키에 여러 줄인 표 (순서 유지)
    private static void GroupBy<T>(List<T> list, Func<T, string> key, Dictionary<string, List<T>> dic)
    {
        if (list == null)
            return;

        foreach (var item in list)
        {
            string id = key(item);
            if (string.IsNullOrEmpty(id))
                continue;

            if (!dic.TryGetValue(id, out var rows))
                dic[id] = rows = new List<T>();
            rows.Add(item);
        }
    }

    // id 가 겹치면 먼저 나온 것을 쓴다. 중복은 시트 실수이므로 경고를 남긴다.
    private static Dictionary<string, T> Index<T>(List<T> list, Func<T, string> key, string typeName)
    {
        var dic = new Dictionary<string, T>();
        if (list == null)
            return dic;

        foreach (var item in list)
        {
            string id = key(item);
            if (string.IsNullOrEmpty(id))
                continue;

            if (!dic.TryAdd(id, item))
                Debug.LogWarning($"[GameTables] {typeName} 에 중복된 id 가 있습니다: {id}");
        }
        return dic;
    }

    private static T Get<T>(Dictionary<string, T> dic, string id) where T : class
    {
        if (string.IsNullOrEmpty(id))
            return null;

        return dic.TryGetValue(id, out T data) ? data : null;
    }
}
