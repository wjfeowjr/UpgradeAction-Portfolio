# Damn Adventure — 코드 포트폴리오

세 명의 캐릭터를 교체하며 싸우는 2D 액션 RPG입니다. 이 저장소에는 스크립트 코드(`Assets/Scripts`, `Assets/Editor`)만 정리해 두었습니다.

| 항목 | 내용 |
| --- | --- |
| 엔진 | Unity 6 (6000.3), URP 2D |
| 언어 | C# |
| 주요 라이브러리 | UniTask, DOTween, Input System, TextMeshPro |
| 코드 규모 | C# 파일 397개, 약 41,000줄 (Steamworks.NET 제외) |

```
Assets/Scripts
├─ Core/        부트스트랩, 서비스 레지스트리, 데이터 테이블, 세이브, 씬 전환, 입력, 설정
├─ Character/   Character와 Player/Monster/Npc, 파츠, 스킬, 패턴, 패시브
├─ Combat/      히트박스, 피격 판정, 투사체, 스폰
├─ Progression/ 골드, 아이템, 스킬 성장, 유물, 파티, 방 진행 (세이브 참여자)
├─ World/       방, 방 연출, 맵 오브젝트, 카메라
├─ UI/          HUD(MVP), 팝업, 상호작용 UI
└─ Audio/       배경음, 효과음
```

## 목차

- [SOLID 원칙 적용](#solid-원칙-적용)
  - [SRP — 단일 책임](#srp--단일-책임)
  - [OCP — 개방·폐쇄](#ocp--개방폐쇄)
  - [LSP — 리스코프 치환](#lsp--리스코프-치환)
  - [ISP — 인터페이스 분리](#isp--인터페이스-분리)
  - [DIP — 의존성 역전](#dip--의존성-역전)
- [사용한 디자인 패턴](#사용한-디자인-패턴)
- [유니티 실행 순서에 맞춘 설계](#유니티-실행-순서에-맞춘-설계)
- [데이터 로딩 방식](#데이터-로딩-방식)
- [자료구조 사용 방식](#자료구조-사용-방식)

## SOLID 원칙 적용

### SRP — 단일 책임

전역 매니저나 싱글턴을 두지 않고 입력, 세이브, 진행도, 오브젝트 풀, UI, 텍스트를 각각 별도의 서비스로 분리했습니다. 각 서비스가 자신의 상태를 직접 관리하도록 구성했습니다.

전투 판정도 히트박스 제어, 피해 계산, 오브젝트 생성을 세 클래스로 나눠 두었습니다.

| 클래스 | 역할 |
| --- | --- |
| `Attack` | 히트박스 관리 (콜라이더 활성 시점 제어, 동일 대상 중복 타격 방지) |
| `HitResolver` | 피격 규칙 처리 (진영, 무적, 반격, 피해량, 디버프, 리액션) |
| `CombatSpawner` | 테이블 데이터를 읽어 이펙트, 히트박스, 투사체 생성 |

```cs
// Combat/HitResolver.cs
public void Resolve(Attack attack, Collider2D col)
{
    var info = attack.Info;
    var caster = attack.Caster;

    if (info.destroyProjectile && TryDestroyProjectile(caster, col))
        return;

    var target = col.GetComponent<Character>();
    if (!target)
        return;

    if (!IsEnemy(caster, target))
        return;
    ...
    if (TryCounter(attack, target))
        return;

    bool critical = RollCritical(caster, info);
    int damage = ApplyDamage(caster, info, target, critical, isTrapAttack);
    ...
}
```

세이브 구조도 비슷합니다. `SaveService`가 모든 데이터를 한 번에 긁어모으는 대신, 각 시스템이 `ISaveParticipant`를 구현해 자신이 담당하는 섹션만 읽고 씁니다.

```cs
// Core/Save/ISaveParticipant.cs
// 각 시스템은 SaveData 에서 자기 섹션만 다룬다. 다른 시스템의 섹션을 건드리지 않는다.
public interface ISaveParticipant
{
    void OnNewGame(SaveData data);   // 새 게임: 자기 섹션을 기본값으로
    void OnLoaded(SaveData data);    // 로드 직후: 자기 섹션을 읽어 런타임 상태를 만든다
    void OnSaving(SaveData data);    // 저장 직전: 런타임 상태를 자기 섹션에 기록한다
}
```

참여 클래스: `Wallet`, `ItemInventory`, `NpcProgress`, `SkillProgression`, `RelicInventory`, `EquipmentInventory`, `PartyRoster`, `RoomProgress`, `PlayRecord`, `PotionUpgrade`

### OCP — 개방·폐쇄

새 기능을 추가할 때 기존 코드를 수정하지 않고 클래스 파일 하나와 등록 코드 한 줄만 더하는 구조로 통일했습니다. 아래 세 영역에서 같은 방식을 씁니다.

| 확장 지점 | 등록 위치 | 구현 수 |
| --- | --- | --- |
| 캐릭터 패시브 (`PlayerPassiveBase`) | `PassiveRegistry` | 3 |
| 방 연출 (`IRoomProduction`) | `RoomProductions` | 12 |
| 대화 종료 이벤트 (`IDialogueEvent`) | `GameBootstrap` → `DialogueEventRunner` | 2 |

패시브는 파일 단위로 분리되어 있고 `Player`는 정해진 훅 메서드만 호출합니다. 덕분에 패시브가 늘어나도 `Player` 코드는 건드리지 않습니다.

```cs
// Character/Player/Passive/PassiveRegistry.cs
// 패시브를 추가할 때는 파일 하나와 여기 한 줄이면 된다.
static PassiveRegistry()
{
    Register(new FuryPassive());
    Register(new SmileShotPassive());
    Register(new IronManPassive());
}
```

```cs
// Character/Player/Passive/FuryPassive.cs — 필요한 훅만 override 한다
public class FuryPassive : PlayerPassiveBase
{
    public const string PassiveId = "Fury";
    private const string ExplosionId = "Berserker_FuryExplosion";

    public override string Id => PassiveId;

    public override void OnGainResource(IPassiveHost host)
    {
        if (host.Resource < host.MaxResource)
            return;

        host.SpawnAttackAtCenter(ExplosionId);
        var data = host.GetPassiveData(Id);
        host.AddBuff(data.buffId, data.buffValue, data.buffTime, 0);
        host.Resource = 0;
    }
}
```

방 연출은 `Rooms.json`에 정의된 트리거 번호로 찾아 실행합니다.

```cs
// World/Room/Productions/IRoomProduction.cs
private static readonly Dictionary<int, Func<IRoomProduction>> table = new()
{
    { 1, () => new OpeningProduction() },
    { 4, () => new ArenaProduction() },
    { 5, () => new TreantBattleProduction() },
    { 6, () => new SunBattleProduction() },
    ...
    { 13, () => new BossRoomProduction(ConstValues.Golem, EMonsterType.MiniBoss) },
};
```

### LSP — 리스코프 치환

호출하는 쪽이 구체적인 하위 타입을 신경 쓰지 않아도 되도록 반환 규칙과 기본 동작을 맞췄습니다.

**스킬과 몬스터 패턴:** 플레이어 스킬 15개와 몬스터 패턴 12개 모두 "끝까지 실행되면 `true`, 중간에 끊기면 `false`"를 반환합니다. 쿨타임, 아머, 종료 후 상태 복구 같은 공통 처리는 실행 측(`Player`, `Monster`)에서 일괄 관리하므로 어떤 스킬이나 패턴이든 동일한 코드로 실행하고 정리할 수 있습니다.

```cs
// Character/Player/Skills/PlayerSkill.cs
public abstract class PlayerSkill
{
    public abstract string Id { get; }

    // 끝까지 실행했으면 true, 취소됐으면 false
    public abstract UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct);

    // 취소됐을 때 정리
    public virtual void OnCanceled(IPlayerSkillHost host) { }
}
```

**캐릭터 계층:** `Player`, `Monster`, `Npc`가 모두 `Character`를 상속합니다. 방 연출에서는 NPC도 `Character` 타입으로 다뤄 띄우기(`Airborne`)나 이동(`EpisodeMove`) 같은 연출 메서드를 플레이어·몬스터와 똑같이 재사용합니다.

### ISP — 인터페이스 분리

클래스 전체를 그대로 넘기지 않고, 사용하는 쪽에 실제로 필요한 기능만 추려 인터페이스로 전달했습니다.

| 인터페이스 | 구현 | 사용 측 |
| --- | --- | --- |
| `IPassiveHost` | `Player` | 패시브 |
| `IPlayerSkillHost` | `Player` | 스킬 |
| `IMonsterPatternHost` | `Monster` | 몬스터 패턴 |
| `IMonsterEvents` 등 이벤트 인터페이스 | 각 채널 | 이벤트 구독 측 |

`Player`는 `IPassiveHost`를 명시적으로 구현해 패시브 전용 메서드가 `Player`의 공개 API에 노출되지 않도록 막았습니다.

```cs
// Character/Player/Passive/IPassiveHost.cs
public interface IPassiveHost
{
    int Resource { get; set; }
    int MaxResource { get; }
    bool IsActive { get; }
    PassiveData GetPassiveData(string passiveId);
    void AddBuff(string buffId, int buffValue, float buffTime, int buffCount);
    void AddShield(string sourceId, int amount, float duration);
    void SpawnAttackAtCenter(string attackId);
    ...
}

// Character/Player/Player.cs
int IPassiveHost.MaxResource => resource.Max;
PassiveData IPassiveHost.GetPassiveData(string passiveId) => tables.GetPassive(passiveId);
void IPassiveHost.SpawnAttackAtCenter(string attackId) => SpawnAttack(attackId, centerPos);
```

이벤트 채널도 발행 측과 구독 측이 참조하는 타입을 분리했습니다. 구독 측은 이벤트만 선언된 인터페이스를 받기 때문에 임의로 이벤트를 발생시킬 수 없습니다.

```cs
// Core/Channels/MonsterChannel.cs
public interface IMonsterEvents
{
    event Action<Monster, int, Vector2> Died;   // 듣는 쪽 (재화 · 아레나 · 퀘스트)
}

public class MonsterChannel : IMonsterEvents
{
    public event Action<Monster, int, Vector2> Died;
    public void RaiseDied(Monster monster, int gold, Vector2 position) => Died?.Invoke(monster, gold, position);  // 알리는 쪽 (Monster)
}
```

### DIP — 의존성 역전

일반 C# 클래스는 생성자로 인터페이스를 주입받습니다. 구체 구현을 선택해 조립하는 코드는 `GameBootstrap` 한 곳에만 모아 두었습니다.

```cs
// Core/Bootstrap/GameBootstrap.cs
var storage = new JsonFileSaveStorage(Path.Combine(Application.persistentDataPath, SaveConst.FolderName));
var naming = new SaveSlotNaming(BuildFlavor.IsEditor, BuildFlavor.IsDemo);
var migrator = new SaveMigrator(SaveConst.CurrentVersion, Array.Empty<ISaveMigration>());
Services.Register<ISaveService>(new SaveService(storage, naming, migrator));

wallet = new Wallet(Services.Get<GoldChannel>(), Services.Get<IMonsterEvents>());
Services.Register<IWallet>(wallet);
Services.Get<ISaveService>().Register(wallet);
```

`SaveService` 역시 파일 시스템에 직접 의존하지 않고 `ISaveStorage`를 통해 저장 작업을 위임합니다.

```cs
// Core/Save/ISaveStorage.cs
public interface ISaveStorage
{
    bool Exists(string name);
    void Write<T>(string name, T data);
    bool TryRead<T>(string name, out T data);
    void Delete(string name);
    void Copy(string srcName, string dstName);
}
```

전투 판정(`HitResolver`)도 카메라 흔들림이나 콤보 기록기를 구체 클래스 대신 `ICameraShaker`, `IComboRecorder`로 받도록 처리했습니다.

## 사용한 디자인 패턴

| 패턴 | 적용 위치 |
| --- | --- |
| [Composition Root + Service Locator](#composition-root--service-locator) | `GameBootstrap`, `Services` |
| [Object Pool](#object-pool) | `ObjectPool`, `WorldUIPool` |
| [MVP](#mvp) | `HudPresenter` → 영역별 Presenter / `UI*View` |
| [Observer](#observer) | `Core/Channels`, C# event |
| [Strategy](#strategy) | `PlayerSkill`, `MonsterPattern`, `IRoomProduction`, `IDialogueEvent` |
| [Template Method](#template-method) | `Monster.CreatePatterns`, `Player.CreateSkills`, `PlayerPassiveBase` |
| [Facade](#facade) | `ISaveService`, `Room.Stage` |

### Composition Root + Service Locator

`GameBootstrap`은 첫 씬이 로드되기 전에 자동으로 생성되어 필요한 서비스를 조립합니다. 별도로 씬에 배치할 필요가 없습니다.

```cs
// Core/Bootstrap/GameBootstrap.cs
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void Initialize()
{
    Services.Clear();   // 도메인 리로드를 끈 경우 이전 플레이의 등록이 남아 있다

    var go = new GameObject(nameof(GameBootstrap));
    DontDestroyOnLoad(go);
    go.AddComponent<GameBootstrap>().Compose();
}
```

`Services`는 타입을 키로 인스턴스를 보관하는 51줄짜리 딕셔너리입니다. 사용 기준은 간단합니다.

- 일반 C# 클래스는 생성자로 의존성을 주입받고 `Services`를 직접 참조하지 않습니다.
- 씬이나 프리팹의 `MonoBehaviour`처럼 생성자 주입이 불가능한 객체만 `Services`에서 꺼내 씁니다.

씬에 종속된 서비스는 `Awake`에서 등록하고 `OnDestroy`에서 해제합니다.

```cs
// UI/Common/UICanvas.cs (Battle 씬의 HUD)
private void Awake()     { ... Services.Register<IHud>(this); }
private void OnDestroy() { ... Services.Unregister<IHud>(this); }

// Core/Services/Services.cs — 그사이 다른 것이 등록됐으면 지우지 않는다
public static void Unregister<T>(T service) where T : class
{
    if (registry.TryGetValue(typeof(T), out object found) && ReferenceEquals(found, service))
        registry.Remove(typeof(T));
}
```

### Object Pool

이펙트, 투사체, 캐릭터는 `IObjectPool`에서, HP 바나 말풍선 같은 월드 UI는 `IWorldUIPool`에서 재사용합니다. 풀에 등록할 프리팹 목록은 에디터 단계에서 `PoolPrefabCatalog`(ScriptableObject)에 미리 캐싱해 둡니다.

```cs
// Core/Pool/ObjectPool.cs
public GameObject Spawn(string id, Vector3 position)
{
    var go = FindInactive(id) ?? Create(id);
    if (!go)
        return null;

    go.transform.position = position;
    go.SetActive(true);
    ResetParticles(go);
    return go;
}
```

### MVP

HUD는 화면 그리기만 담당하는 View(`MonoBehaviour`)와 이벤트를 구독해 View를 갱신하는 Presenter(일반 C# 클래스)로 분리했습니다. `HudPresenter`는 하위 영역 Presenter 6개의 생성과 해제만 관리하며, 외부에서 일일이 `Refresh*`를 호출할 필요가 없도록 이벤트 기반으로 동작합니다.

```cs
// UI/Hud/ComboPresenter.cs
public class ComboPresenter : IDisposable
{
    private readonly UIComboView view;
    private readonly IComboCounter combo;

    public ComboPresenter(UIComboView view, IComboCounter combo)
    {
        this.view = view;
        this.combo = combo;

        view.Hide();
        combo.Increased += view.Show;
    }

    public void Dispose() => combo.Increased -= view.Show;
}
```

### Observer

몬스터 사망, 골드 획득, 지역 이동, 보스 체력 변동 등은 채널을 통해 전파합니다. 발행하는 쪽은 구독자를 알 필요가 없습니다.

```cs
// Core/Bootstrap/GameBootstrap.cs — 알리는 쪽은 구체 타입을, 받는 쪽은 인터페이스를 쓴다
RegisterChannel<GoldChannel, IGoldEvents>(new GoldChannel());
RegisterChannel<MonsterChannel, IMonsterEvents>(new MonsterChannel());
RegisterChannel<BossHealthChannel, IBossHealthEvents>(new BossHealthChannel());

// Progression/Wallet.cs — 몬스터를 처치하면 골드를 얻는다
public Wallet(GoldChannel channel, IMonsterEvents monsters)
{
    this.channel = channel;
    this.monsters = monsters;
    monsters.Died += OnMonsterDied;
}
```

### Strategy

상황에 따라 달라지는 로직은 별도 객체로 분리하고, 실행 측에서는 공통 타입만 참조합니다.

| 공통 타입 | 구현 수 | 실행 측 |
| --- | --- | --- |
| `PlayerSkill` | 15 | `Player` (쿨타임, 아머, 복구) |
| `MonsterPattern` | 12 | `Monster` + `MonsterPatternBook` (패턴 선택, 쿨타임) |
| `IRoomProduction` | 12 | `Room` (트리거 번호로 선택) |
| `IDialogueEvent` | 2 | `DialogueEventRunner` (대사 데이터의 `endEvent`로 선택) |

### Template Method

전체 생명주기와 기본 흐름은 부모 클래스가 잡고, 달라지는 부분만 하위 클래스에서 구현하도록 했습니다. 예를 들어 `Monster`가 AI와 피격, 생명주기를 전부 처리하고 개별 몬스터 클래스는 사용할 패턴 목록만 반환합니다.

```cs
// Character/Monster/Monster.cs
protected abstract MonsterPattern[] CreatePatterns();

protected override void Awake()
{
    base.Awake();
    ...
    profile = Services.Get<MonsterProfiles>().Get(MonsterId);   // 수치는 Monster.json
    patternBook.Init(profile);
    patterns = CreatePatterns() ?? Array.Empty<MonsterPattern>();
}

// Character/Monster/Normal/Monster_Bat.cs — 몬스터 하나 = 패턴 목록
protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
{
    new AimedMissilePattern(attackPos, 0.7f, 0.6f),
};
```

캐릭터별 스킬을 구성하는 `Player.CreateSkills`나 빈 훅 5개 중 필요한 것만 override하는 `PlayerPassiveBase`도 같은 구조입니다.

### Facade

내부 구조가 복잡한 영역 앞에는 단순한 진입점을 하나 두었습니다.

- **`ISaveService`**: 외부에서 `Save()`, `Load(slot)`, `NewGame(slot)`만 호출하면 내부에서 파일 저장(`ISaveStorage`), 슬롯 네이밍(`SaveSlotNaming`), 버전 마이그레이션(`SaveMigrator`), 각 참여자 호출을 순서대로 처리합니다.
- **`Room.Stage`**: 방 연출 코드가 `Room` 내부 상태에 접근할 때 거치는 전용 클래스입니다. `Room` 안의 중첩 클래스로 만들어 `private` 필드를 외부에 직접 열지 않고 필요한 것만 전달합니다.

```cs
// World/Room/Room.Stage.cs
public partial class Room
{
    public Stage ProductionStage => stage ??= new Stage(this);

    public sealed class Stage
    {
        private readonly Room room;
        public Stage(Room room) => this.room = room;

        public Monster[] Bosses => room.bosses;
        public Npc[] Npcs => room.npc;
        public string Talk(int idx) => Services.Get<ILocalization>().GetTalk(idx);
        ...
    }
}
```

## 유니티 실행 순서에 맞춘 설계

### 실행 흐름

| 시점 | 처리 내용 | 관련 코드 |
| --- | --- | --- |
| `BeforeSceneLoad` | 서비스 조립, 레터박스 컴포넌트 부착, 예외 수집기 등록 | `GameBootstrap.Initialize`, `LetterboxManager`, `ExceptionReporter` |
| 씬 `Awake` | 씬 서비스 등록, 컴포넌트 참조 확보 | `RoomManager`, `UICanvas`, `FollowCamera` |
| `OnEnable` | 이벤트 구독, 풀 재사용 시 상태 초기화 | `Character`, `Monster`, `Npc`, `FollowCamera` |
| `Start` | 다른 오브젝트 초기화 이후 실행할 로직 | `RoomManager`, `UICanvas`, `GameBootstrap` |
| `Update` / `FixedUpdate` / `LateUpdate` | 입력·버프 / 물리 / 카메라 | `Character`, `FollowCamera`, `DashAfterImage` |
| 씬 전환 | 페이드 아웃 → 상태 정리 → 씬 로드 → 페이드 인 | `SceneLoader.LoadAsync` |
| `OnDisable` / `OnDestroy` | 구독 해제, 서비스 해제, 취소 토큰 취소 | `Character`, `RoomManager`, `UICanvas` |
| 포커스 이탈 / 종료 | 설정값을 디스크에 저장 | `GameBootstrap` |

### 첫 씬보다 먼저: BeforeSceneLoad

`GameBootstrap`이 첫 씬의 `Awake`보다 먼저 실행되기 때문에, 씬 안의 오브젝트들은 `Awake` 시점부터 안전하게 서비스를 꺼내 쓸 수 있습니다.

`Compose` 내부에서는 의존하는 서비스가 항상 뒤에 초기화되도록 순서를 고정했습니다.

```cs
// Core/Bootstrap/GameBootstrap.cs
private void Compose()
{
    ComposeSettings();      // PlayerPrefs 설정
    ComposeAudio();         // 오디오는 설정의 볼륨을 쓴다
    ComposeInput();
    ComposeData();          // 정적 테이블, 언어
    ComposeSave();
    ComposeProgression();   // 세이브 참여자들은 테이블과 세이브 서비스를 쓴다
    ComposeFeedback();      // 풀, 카메라 흔들림, 전투 판정, 대화
    ComposeUI();            // 팝업, 씬 로더, 게임 세션
    ...
}

private void ComposeData()
{
    var tables = new GameTables();
    Services.Register(tables);

    // 타이틀 화면이 Awake 에서 꺼내므로 씬보다 먼저 등록한다
    localization = new Localization(tables, Services.Get<GameplayOptions>().Language);
    Services.Register<ILocalization>(localization);
}
```

세이브 참여자 역시 등록된 순서대로 호출됩니다. 기본 스킬과 유물을 지급하는 `StartingLoadout`은 기존 스킬·유물 데이터를 먼저 읽은 뒤에 실행돼야 해서 가장 마지막에 등록했습니다.

```cs
// 안내 기록 · 보스 집계 · 늘어난 포션 수 · 처음 스킬과 유물 슬롯 (스킬 · 유물보다 뒤에 등록)
Services.Get<ISaveService>().Register(playRecord);
Services.Get<ISaveService>().Register(potions);
Services.Get<ISaveService>().Register(new StartingLoadout(skillProgression, relics));
```

### Start로 미루는 작업

`AudioMixer.SetFloat`은 첫 씬이 로드되기 전에 호출하면 값이 반영되지 않습니다. 그래서 저장된 볼륨 적용은 `Start`로 미뤘습니다.

```cs
// Core/Bootstrap/GameBootstrap.cs
private void Start()
{
    // AudioMixer.SetFloat 은 첫 씬이 뜨기 전에 호출하면 무시되므로 여기서 저장된 볼륨을 적용한다
    mixerApplier?.Apply();
}
```

`LetterboxManager`는 `GameBootstrap`이 자기 오브젝트에 붙이며 매 프레임 `Camera.allCameras`를 검사해 16:9 영역을 적용합니다. 덕분에 씬 전환이나 카메라 활성 시점을 별도로 추적할 필요가 없습니다.

### 씬 오브젝트: Awake / OnEnable / Start

| 단계 | 역할 |
| --- | --- |
| `Awake` | 자신의 컴포넌트와 서비스 참조를 확보하고, 자신을 서비스로 등록 |
| `OnEnable` / `OnDisable` | 이벤트 구독 및 해제 |
| `Start` | 다른 오브젝트가 `Awake`에서 등록해 둔 서비스 사용 |

```cs
// World/Room/RoomManager.cs
private void Awake()
{
    // 타이틀을 거치지 않고 전투 씬을 열면 타이틀로 보낸다
    if (!Services.Get<IGameSession>().Started) { SceneManager.LoadScene(ConstValues.TitleScene); return; }

    Services.Register<IRoomWorld>(this);
    navigator = new RoomNavigator(...);
    Services.Register<IRoomNavigator>(navigator);
}

private void Start() => StartAsync().Forget();

private async UniTaskVoid StartAsync()
{
    var players = Services.Get<IPlayerPool>();
    players.BuildParty();                        // 파티를 꾸린 뒤

    foreach (var room in totalRoom.RoomArray)    // 방마다 세이브 기록 반영 · 몬스터 배치
    {
        room.InfoSetting();
        room.SetupMonsters();
        ...
    }
    ...                                          // 세이브 지점의 방에서 시작
}

private void OnDestroy()
{
    Services.Unregister<IRoomWorld>(this);
    ...
}
```

```cs
// World/Camera/FollowCamera.cs
private void Awake()
{
    myCamera = GetComponent<Camera>();
    party = Services.Get<IPlayerParty>();
    shake = Services.Get<ICameraShakeSource>();
}

private void OnEnable()  { party.CurrentChanged += OnCurrentChanged; ... }
private void OnDisable() { party.CurrentChanged -= OnCurrentChanged; CancelZoom(); }
private void LateUpdate() => TrackTarget();   // 캐릭터가 이번 프레임에 움직인 뒤 따라간다
```

`UICanvas`도 같은 패턴으로 `Awake`에서 `IHud`를 등록하고, `Start`에서 HUD와 Presenter를 연결합니다.

### 풀 오브젝트: OnEnable에서 초기화

`Awake`는 오브젝트 생애 동안 한 번만 실행됩니다. 풀에서 다시 꺼낼 때마다 초기화해야 하는 값은 모두 `OnEnable`에 두었습니다.

```cs
// Character/Character.cs
protected virtual void OnEnable()
{
    lifetimeSource = new CancellationTokenSource();
    isDie = false;
    // 풀에서 재사용될 때 살아 있는 토큰으로 시작한다
    action.Replace();
    jump.Replace();
    knockBack.Replace();
}

protected virtual void OnDisable()
{
    action.Cancel();
    jump.Cancel();
    knockBack.Cancel();
    lifetimeSource?.Cancel();
    ...
}
```

```cs
// Character/Monster/Monster.cs
protected override void OnEnable()
{
    base.OnEnable();
    stats.Init(profile.BaseStat.Clone());   // 스탯
    patternBook.ResetForSpawn();            // 패턴 상태
    health.ResetForSpawn();                 // 체력
    ...
}
```

`Npc`는 `OnEnable`/`OnDisable` 시점에 `NpcDirectory`에 자신을 등록하고 제거하며, 대화 시스템은 이 목록을 기준으로 화자를 찾습니다.

### 같은 프레임 안의 실행 순서

- `Character.FixedUpdate`는 낙하 속도 제한 → 충돌 검사 → 파생 클래스 처리(`FixedTick`) → 지면 고정 순서로 진행됩니다. 하위 클래스가 `FixedUpdate`를 직접 덮어쓰지 않고 `FixedTick`만 구현하게 해 순서를 보장했습니다.
- 대시 잔상은 무기 스프라이트가 `LateUpdate`에서 갱신된 뒤에 찍혀야 현재 프레임 모습과 어긋나지 않습니다. `[DefaultExecutionOrder(100)]`으로 실행 순서를 늦춰 두었습니다.

```cs
// Character/Player/Parts/DashAfterImage.cs
// 무기 스프라이트는 WeaponSpriteSync 의 LateUpdate 이후에 읽어야 같은 프레임이 되므로 실행 순서를 늦춘다.
[DefaultExecutionOrder(100)]
public class DashAfterImage : MonoBehaviour
```

### 씬 전환

```cs
// Core/Scenes/SceneLoader.cs
public async UniTask LoadAsync(string sceneName)
{
    bgm.FadeOut(FadeOutTime);
    await fader.FadeAsync(0f, 1f, FadeOutTime);

    Unloading?.Invoke(sceneName);        // 시간 정지 요청 · 연출 토큰 · (타이틀로 갈 때) 플레이어 정리

    foreach (var pool in pools)          // 풀 오브젝트는 씬이 바뀌어도 남으므로 거둔다
        pool.DespawnAll();

    KillSceneTweens(SceneManager.GetActiveScene());   // 이 씬 오브젝트에 걸린 트윈 (일시정지 중인 것 포함)

    var loading = SceneManager.LoadSceneAsync(sceneName);
    await UniTask.WaitUntil(() => loading.isDone);

    flow.BaseTimeScale = 1f;             // 이전 씬에서 멈춘 시간이 남지 않게 한다
    await fader.FadeAsync(1f, 0f, FadeInTime);
}
```

`Unloading` 이벤트는 화면이 페이드 아웃된 뒤 이전 씬의 `OnDestroy`보다 먼저 호출됩니다. 이때 씬에 묶여 있던 상태를 한 번에 정리합니다.

- `GameFlow.ClearAll`: 시간 정지를 요청한 팝업이 씬과 함께 사라지면서 해제되지 못한 요청을 비웁니다.
- `ProductionFlow.EndScene`: 모든 연출용 취소 토큰이 씬 토큰에 연결되어 있어, 씬 토큰 하나만 취소하면 진행 중인 연출이 한꺼번에 중단됩니다.

```cs
// Core/Flow/ProductionFlow.cs
public CancellationToken Restart()
{
    // 이전 토큰은 그대로 둔다 (씬 토큰이 취소될 때 함께 취소된다)
    current = CancellationTokenSource.CreateLinkedTokenSource(scene.Token);
    return current.Token;
}

public void EndScene()
{
    scene.Cancel();
    scene.Dispose();
    scene = new CancellationTokenSource();
    current = CancellationTokenSource.CreateLinkedTokenSource(scene.Token);
    ...
}
```

비동기 대기는 `Wait` 유틸을 거칩니다. 취소 시 예외를 던지는 대신 `false`를 반환하므로, 오브젝트가 꺼지거나 씬이 바뀔 때 한 줄로 안전하게 빠져나갈 수 있습니다.

```cs
// Character/Parts/Wait.cs
public static async UniTask<bool> Seconds(float seconds, CancellationToken ct)
{
    return !await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: ct).SuppressCancellationThrow();
}

// 사용
if (!await Wait.Seconds(0.3f, ct)) return;
```

비동기 메서드는 `async void` 없이 두 가지 형태만 사용합니다.

- 후속 작업에서 `await`가 필요하면 `UniTask`를 반환합니다(예: `IRoomProduction.Play`, 씬 로드, 페이드).
- 대기 없이 실행만 시작하는 진입점은 `async UniTaskVoid`로 선언하고 호출 측에서 `.Forget()`을 붙입니다. `Start`, `OnEnable` 같은 유니티 메시지나 `override` 메서드는 반환형을 바꿀 수 없어 한 줄로 위임합니다.
- `MonoBehaviour` 내부 대기는 `destroyCancellationToken`에 연결해 오브젝트가 파괴될 때 함께 취소되도록 했습니다.

```cs
// World/Room/RoomManager.cs
private void Start() => StartAsync().Forget();

private async UniTaskVoid GameOverCycle()
{
    await UniTask.WaitUntil(() => Services.Get<IGameSession>().InGame && CurPlayer.IsDie,
        cancellationToken: destroyCancellationToken);
    ...
    dieCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
    if (!await Wait.Seconds(1.0f, dieCancellation.Token))
        return;
    ...
}
```

`UniTaskVoid` 내부에서 발생한 예외는 `UniTaskScheduler.UnobservedTaskException`으로 모아 `ExceptionReporter`가 기록합니다.

### 종료 처리

```cs
// Core/Bootstrap/GameBootstrap.cs
private void OnApplicationFocus(bool hasFocus)
{
    // 강제 종료에 대비해 포커스를 잃을 때 설정을 디스크에 기록한다
    if (!hasFocus)
        settingsStore?.Flush();
}

private void OnApplicationQuit() => settingsStore?.Flush();

private void OnDestroy()
{
    videoApplier?.Dispose();   // 설정 · 이벤트 구독 해제
    mixerApplier?.Dispose();
    ...
}
```

## 데이터 로딩 방식

| 종류 | 경로 | 담당 클래스 | 로딩 시점 |
| --- | --- | --- | --- |
| 정적 테이블 | `Resources/JsonFolder/*.json` (21개) | `GameTables` | 부트스트랩 시 1회 |
| 에셋 카탈로그 | `Resources/Catalog/*` (ScriptableObject) | `GameBootstrap` | 부트스트랩 시 1회 |
| 세이브 | `Application.persistentDataPath/Save/` | `SaveService` | 슬롯 선택 시 |
| 설정 | `PlayerPrefs` | `AudioOptions`, `VideoOptions`, `GameplayOptions`, `KeyBindingService` | 부트스트랩 시 |

### 정적 테이블: GameTables

JSON을 `JsonUtility`로 파싱한 뒤 생성자에서 ID 기반 딕셔너리를 구성하고, 이후에는 읽기 전용으로 사용합니다.

```cs
// Core/Data/GameTables.cs
public GameTables()
{
    attackById = Index(Load<AttackDataList>("Attack")?.Attack, x => x.id, nameof(AttackData));
    monsterById = Index(Load<MonsterDataList>("Monster")?.Monster, x => x.id, nameof(MonsterData));
    ...
    GroupBy(Load<DialogueChoiceDataList>("DialogueChoice")?.DialogueChoice, x => x.npc, choicesByNpc);   // 한 키에 여러 줄 (순서 유지)
}

private static T Load<T>(string fileName) where T : class
{
    var text = Resources.Load<TextAsset>(Folder + fileName);
    if (!text) { Debug.LogError(...); return null; }
    return JsonUtility.FromJson<T>(text.text);
}

// id 가 겹치면 먼저 나온 것을 쓴다. 중복은 시트 실수이므로 경고를 남긴다.
private static Dictionary<string, T> Index<T>(List<T> list, Func<T, string> key, string typeName)
{
    ...
    if (!dic.TryAdd(id, item))
        Debug.LogWarning($"[GameTables] {typeName} 에 중복된 id 가 있습니다: {id}");
}

public AttackData GetAttack(string id) => Get(attackById, id);
public IReadOnlyList<DialogueChoiceData> GetChoices(string npcId) => ...;
```

- 모든 조회는 `Get*` 메서드를 통하며 리스트에 `Find`를 돌려 선형 탐색하지 않습니다.
- `"a;b;c"`처럼 한 셀에 여러 값이 들어가는 필드는 문자열 그대로 보관하고 사용하는 쪽에서 `TableParse.Split`으로 파싱합니다.
- 파싱 비용이 드는 데이터는 결과를 캐싱합니다. 같은 종류의 몬스터는 `MonsterProfile` 인스턴스 하나를 공유합니다.

```cs
// Character/Monster/MonsterProfile.cs
public MonsterProfile Get(string id)
{
    if (cache.TryGetValue(id, out var profile))
        return profile;

    var data = tables.GetMonster(id);
    profile = data != null ? MonsterProfile.From(data) : null;   // 패턴 · 범위 · 쿨타임 문자열을 한 번만 자른다
    cache[id] = profile;
    return profile;
}
```

### 에셋 카탈로그: ScriptableObject

풀 프리팹(`PoolPrefabCatalog`), 사운드(`SoundCatalog`), 무기 스킨(`WeaponSkinCatalog`) 목록은 `ScriptableObject`로 관리합니다. 에디터 인스펙터의 우클릭 메뉴(Cache Prefabs, Cache Sounds)로 미리 채워 두고 런타임에는 폴더를 탐색하지 않습니다.

만약 카탈로그를 찾지 못하면 에러 로그를 남긴 뒤 Null Object 구현으로 대체해 게임 진행이 멈추지 않도록 했습니다.

```cs
// Core/Bootstrap/GameBootstrap.cs
var catalog = Resources.Load<SoundCatalog>(SoundCatalog.ResourcePath);
if (!catalog)
{
    Debug.LogError(...);
    Services.Register<ISoundPlayer>(new NullSoundPlayer());
    Services.Register<IBgmPlayer>(new NullBgmPlayer());
    return;
}
Services.Register<ISoundPlayer>(new SoundPlayer(catalog, sfxHost));
```

### 세이브: SaveService

슬롯을 선택하면 `GameSession`이 기존 세이브를 불러오거나 새 게임을 생성한 뒤 전투 씬으로 넘어갑니다.

```cs
// Core/Scenes/GameSession.cs
private void Load()
{
    if (saveService.HasSave(Slot))
    {
        // 원본과 .bak 모두 읽지 못했다. 새 게임으로 덮어쓰지 않는다.
        if (!saveService.Load(Slot))
            throw new InvalidOperationException(...);
    }
    else
    {
        saveService.NewGame(Slot);
    }
}
```

`SaveService` 자체는 세이브 데이터의 세부 구조를 알지 못합니다. 각 시스템이 `ISaveParticipant`를 통해 자신의 섹션만 처리합니다.

```cs
// Core/Save/ISaveParticipant.cs
public interface ISaveParticipant
{
    void OnNewGame(SaveData data);   // 자기 섹션을 기본값으로 채운다
    void OnLoaded(SaveData data);    // 자기 섹션을 읽어 런타임 상태를 만든다
    void OnSaving(SaveData data);    // 런타임 상태를 자기 섹션에 기록한다
}

// Core/Save/SaveService.cs
public bool Load(int slot)
{
    if (!TryPeek(slot, out SaveData data))   // 파일 읽기 + 버전 변환
        return false;

    Current = data;
    foreach (var participant in participants)
        participant.OnLoaded(Current);
    return true;
}
```

**파일 쓰기**는 임시 파일에 먼저 기록한 뒤 원본과 교체하는 방식으로 처리합니다. 저장 도중 앱이 종료돼도 원본이 손상되지 않고, 원본이 깨졌을 때는 직전 백업(`.bak`)으로 복구를 시도합니다.

```cs
// Core/Save/JsonFileSaveStorage.cs
File.WriteAllText(tempPath, json, Utf8NoBom);

if (File.Exists(path))
    File.Replace(tempPath, path, path + BackupExtension);
else
    File.Move(tempPath, path); // 최초 저장은 원본이 없어서 Replace 불가

public bool TryRead<T>(string name, out T data)
{
    if (TryReadFile(path, out data))
        return true;

    // 원본이 없거나 깨졌으면 직전 저장본으로 복구
    return TryReadFile(path + BackupExtension, out data);
}
```

**버전 마이그레이션:** 세이브 스키마가 바뀌면 `ISaveMigration` 구현체를 추가합니다. 로드 시 현재 버전까지 단계적으로 변환합니다.

```cs
// Core/Save/SaveMigrator.cs
public void Migrate(SaveData data)
{
    if (data.version > currentVersion)
        return;   // 더 새로운 빌드에서 만든 세이브. 내리지 않고 그대로 쓴다.

    while (data.version < currentVersion)
    {
        if (migrations.TryGetValue(data.version, out ISaveMigration migration))
            migration.Apply(data);
        data.version++;
    }
}
```

- `JsonUtility`가 `Dictionary` 직렬화를 지원하지 않아 `progress.players`, `relics.owned` 같은 컬렉션은 `List`로 저장합니다. 항목 수가 3~20개 수준이라 선형 탐색으로도 부담이 없습니다.
- 방 상태 기록은 로드할 때마다 씬에 배치된 오브젝트 개수에 맞춰 보정합니다(`Room.InfoSetting`). 업데이트로 방에 상자가 추가되더라도 기존 세이브가 깨지지 않습니다.

### 설정: PlayerPrefs

키 설정, 볼륨, 해상도, 언어는 슬롯과 무관한 기기별 값이므로 세이브 파일과 분리해 `PlayerPrefs`에 저장합니다. 각 항목은 `Setting<T>`로 감싸 키, 기본값, 현재값을 함께 관리합니다.

```cs
// Core/Settings/Setting.cs
public T Value
{
    get => value;
    set
    {
        T sanitized = Sanitize(value);              // 범위 보정
        if (EqualityComparer<T>.Default.Equals(this.value, sanitized))
            return;                                 // 값이 실제로 바뀌었을 때만 알린다

        this.value = sanitized;
        Write(sanitized);
        Changed?.Invoke(sanitized);
        ValueChanged?.Invoke();
    }
}
```

- 해상도는 가로와 세로를 `Vector2Int` 하나로 묶어 다룹니다. 한쪽 값만 바뀐 중간 상태가 적용되는 일을 막기 위해서입니다.
- `OptionsGroup`은 값을 불러온 뒤 `Changed` 이벤트를 한 번 발생시킵니다. `VideoOptionsApplier` 같은 적용 클래스는 `Load` 호출 전에 미리 구독해 두어 초기값이 바로 반영되게 했습니다.

```cs
// Core/Bootstrap/GameBootstrap.cs
// 적용하는 쪽이 먼저 구독해야 Load 의 Changed 로 초기값이 반영된다
videoApplier = new VideoOptionsApplier(video);

audio.Load();
video.Load();
gameplay.Load();
```

## 자료구조 사용 방식

조회 방식과 데이터 크기에 맞춰 자료구조를 골랐습니다.

| 자료구조 | 쓰는 곳 | 고른 이유 |
| --- | --- | --- |
| `Dictionary<K, V>` | 테이블 인덱스(`GameTables`), 사운드 클립, 스킬 상태, NPC 목록, 무기 스프라이트 | id로 자주 찾는 데이터를 O(1)로 조회 |
| `Dictionary<string, List<T>>` | 오브젝트 풀, 대화 선택지 | 한 키에 여러 개 |
| `HashSet<T>` | 시간 정지 요청자, 상호작용 대상, 애니메이터 트리거 | 중복 없는 집합, 추가·제거 결과로 상태 변화 판단 |
| `Stack<T>` | 데미지 숫자 풀 | 쉬는 객체를 꺼내고 돌려놓기만 하면 됨 |
| `List<T>` | 세이브 데이터, 버프 목록, 파티 | 직렬화 가능, 3~20개라 선형 탐색으로 충분 |
| `struct` | 행동 규칙, 유물 스탯, 특성 값 | 작은 값 묶음, 복사로 원본 보호 |
| `IReadOnlyList<T>` | 테이블 행, 스킬 목록, 몬스터 프로필 | 밖에서 읽기만 하도록 노출 |

### Dictionary: id 조회

테이블뿐 아니라 매 프레임 조회하는 곳도 딕셔너리를 씁니다. 무기 스킨은 플레이어의 현재 몸 스프라이트를 키로 무기 스프라이트를 찾습니다. 프레임마다 호출되므로 처음 한 번 딕셔너리를 만들어 두고 이후에는 조회만 합니다.

```cs
// Character/Player/Parts/WeaponSkin.cs
public Sprite GetWeapon(Sprite body)
{
    if (weaponByBody == null)
    {
        weaponByBody = new Dictionary<Sprite, Sprite>(frames.Count);
        foreach (var frame in frames)
            if (frame.body)
                weaponByBody[frame.body] = frame.weapon;
    }

    return weaponByBody.TryGetValue(body, out var weapon) ? weapon : null;
}
```

버프 이펙트도 버프 타입(enum)을 키로 이펙트 오브젝트를 찾습니다.

**원본과 현재 값 두 벌:** 스킬과 행동 규칙은 테이블에서 만든 원본과, 특성이 적용된 현재 값을 따로 둡니다. 특성이 바뀌면 원본에서 다시 계산하므로 같은 특성이 두 번 쌓이지 않습니다.

```cs
// Character/Player/Parts/PlayerActionRules.cs
private readonly Dictionary<string, ActionRule> origins = new();   // 테이블 값
private readonly Dictionary<string, ActionRule> rules = new();     // 특성 적용 값

public void ApplyAttributes(ISkillAttributeQuery attributes)
{
    foreach (var pair in origins)
    {
        var rule = pair.Value;            // struct 라 복사본을 고친다
        foreach (var upgrade in attributes.GetUpgrades(pair.Key))
        {
            ...
            rule.canMove = true;
            rule.moveRatio = upgrade.upgradeValue;
        }
        rules[pair.Key] = rule;
    }
}
```

### Dictionary + List: 오브젝트 풀

프리팹 id마다 생성한 인스턴스 목록을 둡니다. 꺼낼 때는 그 id의 목록에서 꺼져 있는 것을 찾고, 없으면 새로 만듭니다.

```cs
// Core/Pool/ObjectPool.cs
private readonly Dictionary<string, GameObject> prefabById = new();
private readonly Dictionary<string, List<GameObject>> instancesById = new();

private GameObject FindInactive(string id)
{
    if (!instancesById.TryGetValue(id, out var list))
        return null;

    foreach (var go in list)
        if (go && !go.activeSelf)
            return go;
    return null;
}
```

### HashSet: 요청자 집합

시간 정지는 여러 곳(팝업, 연출)에서 동시에 요청할 수 있습니다. 숫자 카운터 대신 요청한 객체를 집합에 담아, 같은 객체가 두 번 요청하거나 두 번 해제해도 상태가 어긋나지 않게 했습니다. `Add`/`Remove`의 반환값으로 실제로 바뀌었을 때만 적용합니다.

```cs
// Core/Flow/GameFlow.cs
private readonly HashSet<object> timeHolders = new();

public bool IsTimeStopped => timeHolders.Count > 0;

public void StopTime(object owner)
{
    if (owner != null && timeHolders.Add(owner))
        Apply();
}

public void ResumeTime(object owner)
{
    if (owner != null && timeHolders.Remove(owner))
        Apply();
}
```

상호작용 센서도 같은 방식입니다. `OnTriggerStay2D`는 매 물리 프레임 불리지만, 집합에 처음 들어온 대상에게만 진입을 알립니다.

```cs
// Character/Player/Parts/PlayerInteractionSensor.cs
private void OnTriggerStay2D(Collider2D col)
{
    ...
    var target = col.GetComponent<IPlayerInteractable>();
    if (target != null && touching.Add(target))
        target.OnPlayerEnter(player);
}
```

NPC는 `Awake`에서 애니메이터의 트리거 이름을 집합에 담아 두고, 없는 트리거는 호출하지 않습니다. NPC마다 애니메이터가 달라 일부 트리거가 없기 때문입니다.

### Stack: 데미지 숫자

데미지 숫자는 짧은 시간에 많이 생기고, 어느 것을 다시 쓰든 상관없습니다. 그래서 검색이 필요 없는 스택에 쉬는 객체를 쌓아 두고 꺼내 씁니다.

```cs
// UI/DamageText/DamageTextSpawner.cs
private readonly Stack<DamageText> idle = new();

public void Show(Vector3 position, int value, EDamageText kind, Faction victim)
{
    ...
    var text = idle.Count > 0 ? idle.Pop() : Create();
    text.gameObject.SetActive(true);
    text.Play(position, value, style.format, style.color, style.fontSize);
}
```

### List: 작은 목록과 세이브

- `JsonUtility`는 `Dictionary`를 직렬화하지 못하므로 세이브 데이터(`progress.players`, `relics.owned` 등)는 `List`로 둡니다.
- 버프 목록, 파티 같은 런타임 목록도 10개 안팎이라 `List`로 두고 선형 탐색합니다.
- 테이블 행이나 스킬 목록은 `IReadOnlyList`로 노출해, 받는 쪽이 목록을 바꿀 수 없게 했습니다.
