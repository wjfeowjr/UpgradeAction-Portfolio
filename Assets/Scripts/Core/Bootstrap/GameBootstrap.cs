// 게임 시작 시 서비스를 만들고 등록한다 (컴포지션 루트)
// 첫 씬이 로드되기 전에 자동으로 실행되므로 씬에 배치할 필요가 없다.
// 서비스를 만드는 일만 한다. 게임 로직을 여기에 두지 않는다.

using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameBootstrap : MonoBehaviour
{
    private ISettingsStore settingsStore;
    private VideoOptionsApplier videoApplier;
    private KeyBindingService keyBindings;
    private Localization localization;
    private Wallet wallet;
    private AudioMixerApplier mixerApplier;
    private BgmPlayer bgmPlayer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        // Enter Play Mode Options 로 도메인 리로드를 끈 경우 이전 플레이의 등록이 남아 있다
        Services.Clear();

        var go = new GameObject(nameof(GameBootstrap));
        DontDestroyOnLoad(go);
        go.AddComponent<GameBootstrap>().Compose();
    }

    private void Compose()
    {
        settingsStore = new PlayerPrefsSettingsStore();
        Services.Register(settingsStore);

        ComposeSettings();
        ComposeAudio();
        ComposeInput();
        ComposeData();
        ComposeSave();
        ComposeProgression();
        ComposeFeedback();
        ComposeUI();
        // Steam 스탯 · 위시리스트
        Services.Register<ISteamStats>(gameObject.AddComponent<SteamStats>());
        // 화면 비율 16:9 고정
        gameObject.AddComponent<LetterboxManager>();
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        // 창 테두리의 크기 조절 커서
        gameObject.AddComponent<WindowFrameWatcher>();
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 디버그 콘솔 (` 키)
        DebugConsole.Create(keyBindings.Actions);
#endif
    }

    private void ComposeSettings()
    {
        var audio = new AudioOptions(settingsStore);
        var video = new VideoOptions(settingsStore);
        var gameplay = new GameplayOptions(settingsStore);

        // 적용하는 쪽이 먼저 구독해야 Load 의 Changed 로 초기값이 반영된다
        videoApplier = new VideoOptionsApplier(video);

        audio.Load();
        video.Load();
        gameplay.Load();

        Services.Register(audio);
        Services.Register(video);
        Services.Register(gameplay);
    }

    private void ComposeAudio()
    {
        var catalog = Resources.Load<SoundCatalog>(SoundCatalog.ResourcePath);
        if (!catalog)
        {
            Debug.LogError($"[GameBootstrap] Resources/{SoundCatalog.ResourcePath} 를 찾을 수 없습니다. 소리 없이 진행합니다.");
            Services.Register<ISoundPlayer>(new NullSoundPlayer());
            Services.Register<IBgmPlayer>(new NullBgmPlayer());
            return;
        }

        if (catalog.Mixer)
            mixerApplier = new AudioMixerApplier(Services.Get<AudioOptions>(), catalog.Mixer);
        else
            Debug.LogError("[GameBootstrap] SoundCatalog 에 AudioMixer 가 연결되지 않았습니다.");

        var sfxHost = new GameObject("SoundPlayer");
        sfxHost.transform.SetParent(transform);
        Services.Register<ISoundPlayer>(new SoundPlayer(catalog, sfxHost));

        var bgmHost = new GameObject("BgmPlayer");
        bgmHost.transform.SetParent(transform);
        bgmPlayer = new BgmPlayer(catalog, bgmHost);
        Services.Register<IBgmPlayer>(bgmPlayer);
    }

    private void Start()
    {
        // AudioMixer.SetFloat 은 첫 씬이 뜨기 전에 호출하면 무시되므로 여기서 저장된 볼륨을 적용한다
        mixerApplier?.Apply();
    }

    private void ComposeInput()
    {
        var source = Resources.Load<InputActionAsset>(InputNames.AssetPath);
        if (!source)
            throw new InvalidOperationException($"[GameBootstrap] Resources/{InputNames.AssetPath} 를 찾을 수 없습니다.");

        keyBindings = new KeyBindingService(source, settingsStore);
        Services.Register<IKeyBindingService>(keyBindings);
        Services.Register<IMenuInput>(new MenuInput(keyBindings.Actions));
        Services.Register<IGameFlow>(new GameFlow());
        // 연출 상태 (조작 스위치 · 연출 취소 토큰 · 대화 대열)
        Services.Register<IProductionFlow>(new ProductionFlow());
    }

    private void ComposeData()
    {
        // 정적 테이블 (Resources/JsonFolder, 방 테이블 Rooms 포함)
        var tables = new GameTables();
        Services.Register(tables);

        // 타이틀 화면이 Awake 에서 꺼내므로 씬보다 먼저 등록한다. 언어는 설정(GameplayOptions.Language)을 따라간다
        localization = new Localization(tables, Services.Get<GameplayOptions>().Language);
        Services.Register<ILocalization>(localization);
    }

    private void ComposeSave()
    {
        var storage = new JsonFileSaveStorage(Path.Combine(Application.persistentDataPath, SaveConst.FolderName));
        var naming = new SaveSlotNaming(BuildFlavor.IsEditor, BuildFlavor.IsDemo);

        // 세이브 구조가 바뀌면 여기에 마이그레이션을 추가한다
        var migrator = new SaveMigrator(SaveConst.CurrentVersion, Array.Empty<ISaveMigration>());

        Services.Register<ISaveService>(new SaveService(storage, naming, migrator));
    }

    private void ComposeProgression()
    {
        // 장비 (무기). 플레이어는 장착한 무기에 맞는 스킨을 WeaponSkinCatalog 에서 찾는다.
        var equipment = new EquipmentInventory();
        Services.Register<IEquipmentInventory>(equipment);
        Services.Get<ISaveService>().Register(equipment);

        var weaponSkins = Resources.Load<WeaponSkinCatalog>(WeaponSkinCatalog.ResourcePath);
        if (!weaponSkins)
        {
            Debug.LogError($"[GameBootstrap] Resources/{WeaponSkinCatalog.ResourcePath} 를 찾을 수 없습니다. 프리팹의 무기 스킨을 그대로 씁니다.");
            weaponSkins = ScriptableObject.CreateInstance<WeaponSkinCatalog>();
        }
        Services.Register(weaponSkins);

        // 알림 채널. 알리는 쪽은 구체 타입을, 받는 쪽은 인터페이스를 쓴다.
        RegisterChannel<GoldChannel, IGoldEvents>(new GoldChannel());
        RegisterChannel<MonsterChannel, IMonsterEvents>(new MonsterChannel());
        RegisterChannel<BossHealthChannel, IBossHealthEvents>(new BossHealthChannel());
        RegisterChannel<PickupChannel, IPickupEvents>(new PickupChannel());
        RegisterChannel<PlaceChannel, IPlaceEvents>(new PlaceChannel());

        // 골드
        wallet = new Wallet(Services.Get<GoldChannel>(), Services.Get<IMonsterEvents>());
        Services.Register<IWallet>(wallet);
        Services.Get<ISaveService>().Register(wallet);

        // 아이템 (열쇠 · 재료)
        var items = new ItemInventory(Services.Get<GameTables>());
        Services.Register<IItemInventory>(items);
        Services.Get<ISaveService>().Register(items);

        // 방 진행 (방별 기록 · 세이브 포인트 · 미니맵 체크 표시)
        var roomProgress = new RoomProgress();
        Services.Register<IRoomProgress>(roomProgress);
        Services.Get<ISaveService>().Register(roomProgress);

        // NPC 대화 진행 (최초 대화 · 대화 키)
        var npcProgress = new NpcProgress(Services.Get<GameTables>());
        Services.Register<INpcProgress>(npcProgress);
        Services.Get<ISaveService>().Register(npcProgress);

        // 스킬 · 특성 성장
        var tables = Services.Get<GameTables>();
        Services.Register(new MonsterProfiles(tables));
        var attributeCatalog = new SkillAttributeCatalog(tables.SkillAttributes);
        Services.Register(attributeCatalog);
        var skillProgression = new SkillProgression(attributeCatalog, tables);
        Services.Register<ISkillProgression>(skillProgression);
        Services.Get<ISaveService>().Register(skillProgression);
        Services.Register<ISkillAttributeQuery>(new OwnedSkillAttributes(attributeCatalog, skillProgression));

        // 유물 보관함 · 장착 슬롯
        var relicCatalog = new RelicCatalog(tables);
        Services.Register(relicCatalog);
        var relics = new RelicInventory(relicCatalog);
        Services.Register<IRelicInventory>(relics);
        Services.Get<ISaveService>().Register(relics);

        // 함께 다니는 캐릭터(세이브) · 교체 순서(런타임)
        var roster = new PartyRoster(tables);
        Services.Register<IPartyRoster>(roster);
        Services.Get<ISaveService>().Register(roster);
        var party = new PlayerParty();
        Services.Register(party);
        Services.Register<IPlayerParty>(party);

        // 안내 기록 · 보스 집계 · 늘어난 포션 수 · 처음 스킬과 유물 슬롯 (스킬 · 유물보다 뒤에 등록)
        var playRecord = new PlayRecord(roomProgress);
        Services.Register<IPlayRecord>(playRecord);
        Services.Get<ISaveService>().Register(playRecord);
        var potions = new PotionUpgrade();
        Services.Register<IPotionUpgrade>(potions);
        Services.Get<ISaveService>().Register(potions);
        Services.Get<ISaveService>().Register(new StartingLoadout(skillProgression, relics));
    }

    private void ComposeFeedback()
    {
        // 화면 흔들림: 공격 쪽은 요청(ICameraShaker), 카메라는 읽기(ICameraShakeSource)
        var shaker = new CameraShake(Services.Get<GameplayOptions>());
        Services.Register<ICameraShaker>(shaker);
        Services.Register<ICameraShakeSource>(shaker);

        var catalog = Resources.Load<PoolPrefabCatalog>(PoolPrefabCatalog.ResourcePath);
        if (!catalog)
            Debug.LogError($"[GameBootstrap] Resources/{PoolPrefabCatalog.ResourcePath} 를 찾을 수 없습니다.");

        // 풀에서 만든 오브젝트는 씬이 바뀌어도 유지한다
        var poolRoot = new GameObject("ObjectPool").transform;
        poolRoot.SetParent(transform);
        var pool = new ObjectPool(catalog ? catalog.Prefabs : null, poolRoot);
        Services.Register(pool);
        Services.Register<IObjectPool>(pool);

        CreateWorldUI();

        // 콤보: 플레이어 공격이 몬스터에게 피해를 줄 때마다 오른다 (HUD 가 읽는다)
        var combo = new ComboCounter();
        Services.Register<IComboCounter>(combo);

        // 공격 판정 · 투사체 소환
        var hitResolver = new HitResolver(shaker, combo);
        Services.Register(hitResolver);

        // NPC 대화: 말하는 사람 목록 · 끝 이벤트 · 대사 진행
        var npcDirectory = new NpcDirectory();
        Services.Register(npcDirectory);
        Services.Register<INpcDirectory>(npcDirectory);
        var tables = Services.Get<GameTables>();
        var npcProgress = Services.Get<INpcProgress>();
        var dialogueEvents = new DialogueEventRunner(npcProgress, Services.Get<ISaveService>(),
            new GetSkillEvent(), new QuestClearEvent(tables, Services.Get<IItemInventory>()));
        Services.Register<IDialogueEventRunner>(dialogueEvents);
        Services.Register<IDialoguePlayer>(new DialoguePlayer(tables, npcDirectory, npcProgress, dialogueEvents,
            Services.Get<IMenuInput>(), Services.Get<ISoundPlayer>(), shaker));
        // 캐릭터 셋을 미리 만들어 두는 풀 (합류 · 파티 꾸리기 · 함정 리스폰)
        Services.Register<IPlayerPool>(new PlayerPool(pool, Services.Get<PlayerParty>(), Services.Get<IPartyRoster>(), Services.Get<IPotionUpgrade>()));
        Services.Register(new CombatSpawner(pool, Services.Get<GameTables>(), Services.Get<ISkillAttributeQuery>(),
            Services.Get<ISoundPlayer>(), shaker, hitResolver));
    }

    // 팝업 · 화면 페이드 (Resources/UI/PopupCanvas)
    private void CreateWorldUI()
    {
        var prefab = Resources.Load<WorldUICanvas>(WorldUICanvas.ResourcePath);
        if (!prefab)
        {
            Debug.LogError($"[GameBootstrap] Resources/{WorldUICanvas.ResourcePath} 를 찾을 수 없습니다. 체력바 · 데미지 숫자 없이 진행합니다.");
            Services.Register<IWorldUIPool>(new WorldUIPool(null, transform));
            Services.Register<IDamageTextSpawner>(new NullDamageTextSpawner());
            return;
        }

        var canvas = Instantiate(prefab, transform);
        canvas.name = prefab.name;
        Services.Register<IWorldUIPool>(canvas.Pool);
        Services.Register<IDamageTextSpawner>(canvas.DamageText);
    }

    private void ComposeUI()
    {
        var prefab = Resources.Load<PopupCanvas>(PopupCanvas.ResourcePath);
        if (!prefab)
            throw new InvalidOperationException($"[GameBootstrap] Resources/{PopupCanvas.ResourcePath} 를 찾을 수 없습니다.");

        var popups = Instantiate(prefab, transform);
        popups.name = prefab.name;
        Services.Register<IPopupService>(popups);
        Services.Register(popups.Fader);

        Services.Register<ISceneLoader>(new SceneLoader(popups.Fader, Services.Get<IBgmPlayer>(), Services.Get<IGameFlow>(),
            Services.Get<IObjectPool>(), Services.Get<IWorldUIPool>()));
        // 씬을 떠나면 진행 중인 연출을 모두 취소한다
        var production = Services.Get<IProductionFlow>();
        Services.Get<ISceneLoader>().Unloading += _ => production.EndScene();

        // 한 판의 시작 · 재시작 · 타이틀 복귀 정리
        Services.Register<IGameSession>(new GameSession(Services.Get<ISaveService>(), Services.Get<ISceneLoader>(), Services.Get<IGameFlow>()));
    }

    private static void RegisterChannel<TChannel, TEvents>(TChannel channel)
        where TChannel : class, TEvents
        where TEvents : class
    {
        Services.Register(channel);
        Services.Register<TEvents>(channel);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // 강제 종료에 대비해 포커스를 잃을 때 설정을 디스크에 기록한다
        if (!hasFocus)
            settingsStore?.Flush();
    }

    private void OnApplicationQuit()
    {
        settingsStore?.Flush();
    }

    private void OnDestroy()
    {
        videoApplier?.Dispose();
        mixerApplier?.Dispose();
        bgmPlayer?.Dispose();
        keyBindings?.Dispose();
        wallet?.Dispose();
        localization?.Dispose();
    }
}
